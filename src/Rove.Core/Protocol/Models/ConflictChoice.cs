namespace Rove.Core.Protocol;

/// <summary>The answer for one source path when its name is taken at the destination.</summary>
public record ConflictChoice(string Path, ConflictPolicy Policy);
