using Rove.Core.Services;
using Tmds.DBus.Protocol;

namespace Rove.Portal;

sealed class FileChooserHandler : IPathMethodHandler
{
    public const string ObjectPath = "/org/freedesktop/portal/desktop";
    private const string InterfaceName = "org.freedesktop.impl.portal.FileChooser";
    private const uint ResponseSuccess = 0;
    private const uint ResponseCancelled = 1;
    private const uint ResponseOther = 2;

    private static readonly Lazy<LinuxMimeDatabase> MimeDatabase = new(LinuxMimeDatabase.Load);

    private static readonly ReadOnlyMemory<byte> InterfaceXml =
        """
        <interface name="org.freedesktop.impl.portal.FileChooser">
          <method name="OpenFile">
            <arg type="o" name="handle" direction="in"/>
            <arg type="s" name="app_id" direction="in"/>
            <arg type="s" name="parent_window" direction="in"/>
            <arg type="s" name="title" direction="in"/>
            <arg type="a{sv}" name="options" direction="in"/>
            <arg type="u" name="response" direction="out"/>
            <arg type="a{sv}" name="results" direction="out"/>
          </method>
          <method name="SaveFile">
            <arg type="o" name="handle" direction="in"/>
            <arg type="s" name="app_id" direction="in"/>
            <arg type="s" name="parent_window" direction="in"/>
            <arg type="s" name="title" direction="in"/>
            <arg type="a{sv}" name="options" direction="in"/>
            <arg type="u" name="response" direction="out"/>
            <arg type="a{sv}" name="results" direction="out"/>
          </method>
          <method name="SaveFiles">
            <arg type="o" name="handle" direction="in"/>
            <arg type="s" name="app_id" direction="in"/>
            <arg type="s" name="parent_window" direction="in"/>
            <arg type="s" name="title" direction="in"/>
            <arg type="a{sv}" name="options" direction="in"/>
            <arg type="u" name="response" direction="out"/>
            <arg type="a{sv}" name="results" direction="out"/>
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

        Func<FileChooserCall, PickerRequest>? build = request.MemberAsString switch
        {
            "OpenFile" => BuildOpenFile,
            "SaveFile" => BuildSaveFile,
            "SaveFiles" => BuildSaveFiles,
            _ => null,
        };
        if (build is null)
            return default;

        FileChooserCall call;
        try
        {
            call = FileChooserCall.Read(request);
        }
        catch (Exception ex)
        {
            context.ReplyError("org.freedesktop.DBus.Error.InvalidArgs", ex.Message);
            return default;
        }

        context.DisposesAsynchronously = true;
        _ = RunAndDisposeAsync(call, build, context);
        return default;
    }

    // Every path through here replies exactly once: an app whose dialog never gets an answer
    // waits forever, so any failure becomes an "other" response the app can handle.
    private static async Task RunAndDisposeAsync(
        FileChooserCall call, Func<FileChooserCall, PickerRequest> build, MethodContext context)
    {
        using (context)
        {
            bool replied = false;
            try
            {
                PickerRequest picker = build(call);
                PickerOutcome outcome = await RunPickerAsync(context, call.Handle, picker);
                Reply(context, call, picker, outcome);
                replied = true;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"rove-portal: {call.Member} failed: {ex}");
                if (!replied)
                    ReplyResponse(context, ResponseOther, []);
            }
        }
    }

    internal static PickerRequest BuildOpenFile(FileChooserCall call)
    {
        FileChooserOptions o = call.Options;
        return new PickerRequest(
            StartFolder(o.CurrentFolder, null), o.Multiple, o.Directory,
            o.Directory ? [] : o.Filters, o.SelectedFilter, call.ParentWindow, call.Title);
    }

    internal static PickerRequest BuildSaveFile(FileChooserCall call)
    {
        FileChooserOptions o = call.Options;
        string? fileFolder = o.CurrentFile is { } file ? System.IO.Path.GetDirectoryName(file) : null;
        string name = o.CurrentName
            ?? (o.CurrentFile is { } existing ? System.IO.Path.GetFileName(existing) : null)
            ?? "Untitled";
        return new PickerRequest(
            StartFolder(o.CurrentFolder, fileFolder), Multiple: false, Directory: false,
            o.Filters, o.SelectedFilter, call.ParentWindow, call.Title, SaveName: name);
    }

    internal static PickerRequest BuildSaveFiles(FileChooserCall call)
    {
        FileChooserOptions o = call.Options;
        return new PickerRequest(
            StartFolder(o.CurrentFolder, null), Multiple: false, Directory: true,
            [], 0, call.ParentWindow, call.Title,
            SaveFileNames: o.SaveFileNames.Length > 0 ? o.SaveFileNames : ["Untitled"]);
    }

    internal static string StartFolder(string? currentFolder, string? fallback)
    {
        foreach (string? candidate in new[] { currentFolder, fallback })
        {
            if (candidate is { Length: > 0 } && Directory.Exists(candidate))
                return candidate;
        }
        return HomeDirectory;
    }

    private static async Task<PickerOutcome> RunPickerAsync(MethodContext context, string handle, PickerRequest picker)
    {
        using RovePickerSession session = RovePickerSession.Start(picker);
        bool registered = false;
        try
        {
            context.Connection.AddMethodHandler(new PortalRequest(handle, session.Cancel));
            registered = true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
        }
        try
        {
            return await session.WaitForResultAsync();
        }
        finally
        {
            if (registered)
                context.Connection.RemoveMethodHandler(handle);
        }
    }

    internal static Dictionary<string, VariantValue>? Results(FileChooserCall call, PickerRequest picker, PickerOutcome outcome)
    {
        if (outcome.Chosen is not { Length: > 0 } chosen)
            return null;

        string[] uris = call.Member switch
        {
            "SaveFiles" => [.. (picker.SaveFileNames ?? []).Select(name => ToFileUri(System.IO.Path.Combine(chosen[0], name)))],
            "SaveFile" => [ToFileUri(chosen[0])],
            _ => [.. chosen.Select(ToFileUri)],
        };

        Dictionary<string, VariantValue> results = new() { ["uris"] = VariantValue.Array(uris) };

        VariantValue[] rawFilters = call.Options.RawFilters;
        if (rawFilters.Length > 0 && picker.Filters.Length > 0)
        {
            int index = Math.Clamp(outcome.FilterIndex ?? picker.SelectedFilter, 0, rawFilters.Length - 1);
            results["current_filter"] = rawFilters[index];
        }

        if (call.Options.ChoiceDefaults.Length > 0)
        {
            Array<Struct<string, string>> choices = [];
            foreach ((string id, string value) in call.Options.ChoiceDefaults)
                choices.Add(Struct.Create(id, value));
            results["choices"] = choices;
        }
        return results;
    }

    private static void Reply(MethodContext context, FileChooserCall call, PickerRequest picker, PickerOutcome outcome)
    {
        if (outcome.Failed)
        {
            ReplyResponse(context, ResponseOther, []);
            return;
        }
        if (Results(call, picker, outcome) is { } results)
            ReplyResponse(context, ResponseSuccess, results);
        else
            ReplyResponse(context, ResponseCancelled, []);
    }

    private static void ReplyResponse(MethodContext context, uint response, Dictionary<string, VariantValue> results)
    {
        using var writer = context.CreateReplyWriter("ua{sv}");
        writer.WriteUInt32(response);
        writer.WriteDictionary(results);
        context.Reply(writer.CreateMessage());
    }

    internal static string ToFileUri(string path) => new Uri(path).AbsoluteUri;

    private static string HomeDirectory =>
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    internal readonly record struct FileChooserCall(
        string Member, string Handle, string AppId, string ParentWindow, string Title, FileChooserOptions Options)
    {
        public static FileChooserCall Read(Message message)
        {
            var reader = message.GetBodyReader();
            string handle = reader.ReadObjectPathAsString();
            string appId = reader.ReadString();
            string parentWindow = reader.ReadString();
            string title = reader.ReadString();
            var options = reader.ReadDictionaryOfStringToVariantValue();
            return new FileChooserCall(
                message.MemberAsString ?? "", handle, appId, parentWindow, title,
                FileChooserOptions.Read(options, MimeDatabase.Value.ExtensionsForMimePattern));
        }
    }
}
