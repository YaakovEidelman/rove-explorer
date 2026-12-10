using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rove.Core.Services;

/// <summary>
/// What Rove changed when it claimed folders. <see cref="MimeAppsPath"/> is null for claims made
/// by older Rove versions, which always wrote ~/.config/mimeapps.list.
/// </summary>
public sealed record DefaultFileManagerState(
    [property: JsonPropertyName("priorDefault")] string? PriorDefault,
    [property: JsonPropertyName("mimeAppsPath")] string? MimeAppsPath = null
)
{
    public static DefaultFileManagerState For(string? priorDefault, string mimeAppsPath) => new(priorDefault, mimeAppsPath);

    public static DefaultFileManagerState? Read(string path)
    {
        try
        {
            return File.Exists(path)
                ? JsonSerializer.Deserialize(File.ReadAllText(path), DefaultFileManagerJson.Default.DefaultFileManagerState)
                : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException)
        {
            return null;
        }
    }

    public bool Write(string path)
    {
        try
        {
            if (Path.GetDirectoryName(path) is { Length: > 0 } parent)
                Directory.CreateDirectory(parent);
            File.WriteAllText(path, JsonSerializer.Serialize(this, DefaultFileManagerJson.Default.DefaultFileManagerState));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
        }
    }
}
