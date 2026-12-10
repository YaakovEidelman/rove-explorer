using System.ComponentModel;
using System.Diagnostics;
using Rove.Core.Services;
using Tmds.DBus.Protocol;

namespace Rove.Portal;

sealed class FileManagerHandler : IPathMethodHandler
{
    public const string ObjectPath = "/org/freedesktop/FileManager1";
    private const string InterfaceName = "org.freedesktop.FileManager1";

    private static readonly ReadOnlyMemory<byte> InterfaceXml =
        """
        <interface name="org.freedesktop.FileManager1">
          <method name="ShowFolders">
            <arg type="as" name="URIs" direction="in"/>
            <arg type="s" name="StartupId" direction="in"/>
          </method>
          <method name="ShowItems">
            <arg type="as" name="URIs" direction="in"/>
            <arg type="s" name="StartupId" direction="in"/>
          </method>
          <method name="ShowItemProperties">
            <arg type="as" name="URIs" direction="in"/>
            <arg type="s" name="StartupId" direction="in"/>
          </method>
        </interface>

        """u8.ToArray();

    public string Path => ObjectPath;
    public bool HandlesChildPaths => false;

    public ValueTask HandleMethodAsync(MethodContext context)
    {
        if (context.IsDBusIntrospectRequest)
        {
            context.ReplyIntrospectXml([InterfaceXml]);
            return default;
        }

        var request = context.Request;
        if (request.InterfaceAsString != InterfaceName)
            return default;

        Func<string, string[]?>? launchArgs = request.MemberAsString switch
        {
            "ShowFolders" => FolderLaunchArgs,
            "ShowItems" => ItemLaunchArgs,
            "ShowItemProperties" => ItemLaunchArgs,
            _ => null,
        };
        if (launchArgs is null)
            return default;

        var reader = request.GetBodyReader();
        string[] uris = reader.ReadArrayOfString();

        // One window per folder shown; when several items share a folder, the first is highlighted.
        foreach (string[] args in uris.Select(launchArgs).OfType<string[]>().DistinctBy(ShownFolder))
            LaunchRove(args);

        using var writer = context.CreateReplyWriter(string.Empty);
        context.Reply(writer.CreateMessage());
        return default;
    }

    /// <summary>
    /// Show an item: its folder, with the item highlighted. An item that no longer exists
    /// falls back to its folder.
    /// </summary>
    internal static string[]? ItemLaunchArgs(string uri) =>
        ToLocalPath(uri) is { } path
            ? (Directory.Exists(path) || File.Exists(path) ? [StartLocation.SelectFlag, path] : [ParentOrSelf(path)])
            : null;

    /// <summary>Show a folder: the folder itself, or its parent when it no longer exists.</summary>
    internal static string[]? FolderLaunchArgs(string uri) =>
        ToLocalPath(uri) is { } path ? [Directory.Exists(path) ? path : ParentOrSelf(path)] : null;

    private static string ShownFolder(string[] args) =>
        args[0] == StartLocation.SelectFlag ? ParentOrSelf(args[1]) : args[0];

    private static string ParentOrSelf(string path) =>
        System.IO.Path.GetDirectoryName(path.TrimEnd('/')) is { Length: > 0 } parent ? parent : path;

    internal static string? ToLocalPath(string uri) =>
        Uri.TryCreate(uri, UriKind.Absolute, out Uri? parsed) && parsed.Scheme == Uri.UriSchemeFile
            ? parsed.LocalPath
            : null;

    private static void LaunchRove(string[] args)
    {
        try
        {
            ProcessStartInfo info = new(RoveLaunch.ExecutablePath()) { UseShellExecute = false };
            foreach (string arg in args)
                info.ArgumentList.Add(arg);
            Process.Start(info)?.Dispose();
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException)
        {
            Console.Error.WriteLine($"rove-portal: could not start rove: {ex.Message}");
        }
    }
}
