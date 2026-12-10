using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;

namespace Rove.Core.Services;

[SupportedOSPlatform("windows")]
internal static class WindowsFileOwnership
{
    public static FileOwnership Read(FileSystemInfo info)
    {
        try
        {
            FileSystemSecurity security = info is DirectoryInfo dir
                ? dir.GetAccessControl(AccessControlSections.Owner)
                : ((FileInfo)info).GetAccessControl(AccessControlSections.Owner);
            return new(security.GetOwner(typeof(NTAccount))?.Value, null);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException
            or IdentityNotMappedException or PrivilegeNotHeldException)
        {
            return default;
        }
    }
}
