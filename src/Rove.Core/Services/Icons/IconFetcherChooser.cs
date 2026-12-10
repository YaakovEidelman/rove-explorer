namespace Rove.Core.Services;

public static class IconFetcherChooser
{
    public static IIconFetcher CreateForHost()
    {
        IIconFetcher fetcher = OperatingSystem.IsLinux() ? new LinuxIconFetcher() : new NoIconFetcher();
        return new CacheIconFetcher(fetcher);
    }
}
