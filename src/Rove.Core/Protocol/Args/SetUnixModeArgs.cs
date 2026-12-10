namespace Rove.Core.Protocol;

public record SetUnixModeArgs(string Path, UnixFileMode Mode);
