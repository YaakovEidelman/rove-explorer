using System.Text.Json;
using System.Text.Json.Serialization;

namespace Rove.Core.Services;

/// <summary>
/// What Rove changed when it claimed the file chooser, so giving it back undoes exactly that.
/// <see cref="PriorContent"/> is only set by older Rove versions, which replaced the whole file.
/// </summary>
public sealed record PortalInstallState(
    [property: JsonPropertyName("priorContent")] string? PriorContent,
    [property: JsonPropertyName("configPath")] string? ConfigPath = null,
    [property: JsonPropertyName("createdFile")] bool CreatedFile = false,
    [property: JsonPropertyName("priorValue")] string? PriorValue = null,
    [property: JsonPropertyName("writtenContent")] string? WrittenContent = null,
    [property: JsonPropertyName("version")] int Version = 1
)
{
    public const int KeyEditVersion = 2;

    [JsonIgnore]
    public bool IsWholeFileBackup => Version < KeyEditVersion;

    public static PortalInstallState ForKeyEdit(
        string configPath, bool createdFile, string? priorValue, string writtenContent) =>
        new(null, configPath, createdFile, priorValue, writtenContent, KeyEditVersion);

    public static PortalInstallState? Read(string path)
    {
        try
        {
            return File.Exists(path)
                ? JsonSerializer.Deserialize(File.ReadAllText(path), PortalInstallJson.Default.PortalInstallState)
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
            File.WriteAllText(path, JsonSerializer.Serialize(this, PortalInstallJson.Default.PortalInstallState));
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
