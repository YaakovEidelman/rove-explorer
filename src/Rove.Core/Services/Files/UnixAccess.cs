namespace Rove.Core.Services;

public static class UnixAccess
{
    public static readonly string[] FileLevels = ["None", "Read-only", "Read and write"];
    public static readonly string[] FolderLevels =
        ["None", "List files only", "Access files", "Create and delete files"];

    private const UnixFileMode R = UnixFileMode.OtherRead;
    private const UnixFileMode W = UnixFileMode.OtherWrite;
    private const UnixFileMode X = UnixFileMode.OtherExecute;

    private static readonly UnixFileMode[] FileLevelBits = [0, R, R | W];
    private static readonly UnixFileMode[] FolderLevelBits = [0, R, R | X, R | W | X];

    public static string Describe(UnixFileMode mode, AccessClass who, bool isDirectory)
    {
        int index = LevelIndex(mode, who, isDirectory);
        if (index >= 0)
            return Levels(isDirectory)[index];
        UnixFileMode bits = Bits(mode, who);
        return $"Custom ({(bits.HasFlag(R) ? 'r' : '-')}{(bits.HasFlag(W) ? 'w' : '-')}{(bits.HasFlag(X) ? 'x' : '-')})";
    }

    public static UnixFileMode Step(UnixFileMode mode, AccessClass who, bool isDirectory, int direction)
    {
        UnixFileMode[] levels = isDirectory ? FolderLevelBits : FileLevelBits;
        int index = LevelIndex(mode, who, isDirectory);
        int next = index < 0
            ? (direction > 0 ? 0 : levels.Length - 1)
            : (index + direction + levels.Length) % levels.Length;
        UnixFileMode keep = isDirectory ? 0 : Bits(mode, who) & X;
        return (mode & ~Shift(R | W | X, who)) | Shift(levels[next] | keep, who);
    }

    public static bool IsExecutable(UnixFileMode mode) => mode.HasFlag(UnixFileMode.UserExecute);

    public static UnixFileMode WithExecutable(UnixFileMode mode, bool executable)
    {
        UnixFileMode allExecute = Shift(X, AccessClass.Owner) | Shift(X, AccessClass.Group) | Shift(X, AccessClass.Others);
        if (!executable)
            return mode & ~allExecute;
        UnixFileMode result = mode | UnixFileMode.UserExecute;
        foreach (AccessClass who in (AccessClass[])[AccessClass.Group, AccessClass.Others])
        {
            if (Bits(mode, who).HasFlag(R))
                result |= Shift(X, who);
        }
        return result;
    }

    public static string Format(UnixFileMode mode)
    {
        static char Bit(UnixFileMode mode, UnixFileMode flag, char c) => mode.HasFlag(flag) ? c : '-';
        string bits =
            $"{Bit(mode, UnixFileMode.UserRead, 'r')}{Bit(mode, UnixFileMode.UserWrite, 'w')}{Bit(mode, UnixFileMode.UserExecute, 'x')}" +
            $"{Bit(mode, UnixFileMode.GroupRead, 'r')}{Bit(mode, UnixFileMode.GroupWrite, 'w')}{Bit(mode, UnixFileMode.GroupExecute, 'x')}" +
            $"{Bit(mode, UnixFileMode.OtherRead, 'r')}{Bit(mode, UnixFileMode.OtherWrite, 'w')}{Bit(mode, UnixFileMode.OtherExecute, 'x')}";
        string octal = Convert.ToString((int)mode & 0x1FF, 8).PadLeft(3, '0');
        return $"{bits} ({octal})";
    }

    private static string[] Levels(bool isDirectory) => isDirectory ? FolderLevels : FileLevels;

    private static int LevelIndex(UnixFileMode mode, AccessClass who, bool isDirectory)
    {
        UnixFileMode bits = Bits(mode, who);
        if (!isDirectory)
            bits &= ~X;
        return Array.IndexOf(isDirectory ? FolderLevelBits : FileLevelBits, bits);
    }

    private static UnixFileMode Bits(UnixFileMode mode, AccessClass who) =>
        (UnixFileMode)(((int)mode >> ShiftOf(who)) & 0b111);

    private static UnixFileMode Shift(UnixFileMode bits, AccessClass who) => (UnixFileMode)((int)bits << ShiftOf(who));

    private static int ShiftOf(AccessClass who) => who switch
    {
        AccessClass.Owner => 6,
        AccessClass.Group => 3,
        _ => 0,
    };
}
