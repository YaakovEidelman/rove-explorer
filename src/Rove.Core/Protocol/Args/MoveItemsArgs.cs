namespace Rove.Core.Protocol;

public record MoveItemsArgs(
    string[] Paths,
    string TargetDirectory,
    bool Overwrite,
    ConflictPolicy OnConflict = ConflictPolicy.Fail,
    ConflictChoice[]? Choices = null);
