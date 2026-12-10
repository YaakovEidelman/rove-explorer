namespace Rove.Portal;

/// <summary>What the picker window reported: the chosen paths and filter, or that it was cancelled or failed.</summary>
internal sealed record PickerOutcome(string[]? Chosen, int? FilterIndex, bool Failed)
{
    public const string FilterLinePrefix = "#filter ";

    public static PickerOutcome Cancelled { get; } = new(null, null, false);

    public static PickerOutcome Failure { get; } = new(null, null, true);

    public static PickerOutcome Parse(IEnumerable<string> lines)
    {
        List<string> paths = [];
        int? filter = null;
        foreach (string line in lines)
        {
            if (line.StartsWith(FilterLinePrefix, StringComparison.Ordinal))
            {
                if (int.TryParse(line[FilterLinePrefix.Length..], out int index))
                    filter = index;
            }
            else if (line.Length > 0)
                paths.Add(line);
        }
        return paths.Count == 0 ? Cancelled : new PickerOutcome([.. paths], filter, false);
    }
}
