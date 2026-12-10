namespace Rove.Portal;

/// <summary>Everything the picker window needs to know, turned into <c>rove --picker</c> arguments.</summary>
internal sealed record PickerRequest(
    string StartDirectory,
    bool Multiple,
    bool Directory,
    (string Name, string[] Patterns)[] Filters,
    int SelectedFilter,
    string ParentWindow,
    string Title,
    string? SaveName = null,
    string[]? SaveFileNames = null)
{
    public IEnumerable<string> Arguments(string outputFile)
    {
        yield return "--picker";
        yield return "--start-dir";
        yield return StartDirectory;
        yield return "--out";
        yield return outputFile;
        if (ParentWindow.Length > 0)
        {
            yield return "--parent-window";
            yield return ParentWindow;
        }
        if (Title.Length > 0)
        {
            yield return "--title";
            yield return Title;
        }
        if (Multiple)
            yield return "--multiple";
        if (Directory)
            yield return "--directory";
        if (SaveName is not null)
        {
            yield return "--save-name";
            yield return SaveName;
        }
        foreach (string name in SaveFileNames ?? [])
        {
            yield return "--save-file";
            yield return name;
        }
        foreach ((string name, string[] patterns) in Filters)
        {
            yield return "--filter-name";
            yield return name;
            foreach (string pattern in patterns)
            {
                yield return "--filter-pattern";
                yield return pattern;
            }
        }
        if (Filters.Length > 0)
        {
            yield return "--filter-selected";
            yield return SelectedFilter.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
