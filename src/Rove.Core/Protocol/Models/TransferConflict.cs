namespace Rove.Core.Protocol;

/// <summary>A source whose name is already taken in the target folder.</summary>
public record TransferConflict(string Source, string Destination, bool SourceIsDirectory, bool DestinationIsDirectory)
{
    /// <summary>A folder landing on a folder: Replace means merge.</summary>
    public bool IsMerge => SourceIsDirectory && DestinationIsDirectory;
}
