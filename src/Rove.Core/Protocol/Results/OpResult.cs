namespace Rove.Core.Protocol;

public record OpResult(string Path, bool Ok, string Reason, string? Message, FolderItem? Item)
{
    public const string SkippedReason = "skipped";

    public static OpResult Success(string path, FolderItem? item = null) => new(path, true, "", null, item);
    public static OpResult Failure(string path, string reason, string? message) => new(path, false, reason, message, null);

    /// <summary>The item was deliberately left alone (the user chose Skip).</summary>
    public static OpResult Skipped(string path) => new(path, true, SkippedReason, null, null);

    public bool WasSkipped => Ok && Reason == SkippedReason;
}
