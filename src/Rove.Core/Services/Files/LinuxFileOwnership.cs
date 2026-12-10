using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Rove.Core.Services;

[SupportedOSPlatform("linux")]
internal static class LinuxFileOwnership
{
    private const int AtCurrentDirectory = -100;
    private const int AtSymlinkNoFollow = 0x100;
    private const uint StatxUid = 0x8;
    private const uint StatxGid = 0x10;
    private const int StatxSize = 256;
    private const int UidOffset = 20;
    private const int GidOffset = 24;
    private const int EntrySize = 64;
    private const int LookupBufferSize = 16 * 1024;

    public static FileOwnership Read(string path)
    {
        try
        {
            byte[] stat = new byte[StatxSize];
            if (statx(AtCurrentDirectory, path, AtSymlinkNoFollow, StatxUid | StatxGid, stat) != 0)
                return default;
            uint uid = BitConverter.ToUInt32(stat, UidOffset);
            uint gid = BitConverter.ToUInt32(stat, GidOffset);
            return new(LookUp(uid, getpwuid_r) ?? uid.ToString(), LookUp(gid, getgrgid_r) ?? gid.ToString());
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            return default;
        }
    }

    private delegate int Lookup(uint id, nint entry, nint buffer, nuint size, out nint result);

    private static string? LookUp(uint id, Lookup lookup)
    {
        nint entry = Marshal.AllocHGlobal(EntrySize);
        nint buffer = Marshal.AllocHGlobal(LookupBufferSize);
        try
        {
            if (lookup(id, entry, buffer, LookupBufferSize, out nint found) != 0 || found == 0)
                return null;
            return Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(entry));
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
            Marshal.FreeHGlobal(entry);
        }
    }

    [DllImport("libc", SetLastError = true)]
    private static extern int statx(
        int dirfd, [MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags, uint mask, [Out] byte[] buffer);

    [DllImport("libc")]
    private static extern int getpwuid_r(uint uid, nint entry, nint buffer, nuint size, out nint result);

    [DllImport("libc")]
    private static extern int getgrgid_r(uint gid, nint entry, nint buffer, nuint size, out nint result);
}
