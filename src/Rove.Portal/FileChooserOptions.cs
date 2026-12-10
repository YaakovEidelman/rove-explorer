using System.Text;
using Tmds.DBus.Protocol;

namespace Rove.Portal;

/// <summary>
/// The options an app passes to OpenFile/SaveFile/SaveFiles, read defensively: an option with an
/// unexpected type, or one that fails to parse, is treated as absent rather than failing the
/// whole dialog. See the org.freedesktop.impl.portal.FileChooser spec for what each one means.
/// </summary>
internal sealed record FileChooserOptions(
    bool Multiple,
    bool Directory,
    string? CurrentFolder,
    string? CurrentName,
    string? CurrentFile,
    string[] SaveFileNames,
    (string Name, string[] Patterns)[] Filters,
    VariantValue[] RawFilters,
    int SelectedFilter,
    (string Id, string Value)[] ChoiceDefaults)
{
    public static FileChooserOptions Read(Dictionary<string, VariantValue> options, Func<string, IEnumerable<string>> extensionsForMime)
    {
        VariantValue[] rawFilters = Try(() => ReadFilterGroups(options), []);
        (string Name, string[] Patterns)[] filters = Try(() => rawFilters.Select(g => ResolveFilter(g, extensionsForMime)).ToArray(), []);
        if (filters.Length != rawFilters.Length)
            rawFilters = [];

        return new FileChooserOptions(
            Multiple: Bool(options, "multiple"),
            Directory: Bool(options, "directory"),
            CurrentFolder: PathOption(options, "current_folder"),
            CurrentName: StringOption(options, "current_name"),
            CurrentFile: PathOption(options, "current_file"),
            SaveFileNames: Try(() => ReadSaveFileNames(options), []),
            Filters: filters,
            RawFilters: rawFilters,
            SelectedFilter: Try(() => SelectedFilterIndex(options, filters), 0),
            ChoiceDefaults: Try(() => ReadChoiceDefaults(options), []));
    }

    public static string DecodePath(byte[] bytes) => Encoding.UTF8.GetString(bytes).TrimEnd('\0');

    private static bool Bool(Dictionary<string, VariantValue> options, string key) =>
        options.TryGetValue(key, out VariantValue value) && value.Type == VariantValueType.Bool && value.GetBool();

    private static string? StringOption(Dictionary<string, VariantValue> options, string key) =>
        options.TryGetValue(key, out VariantValue value) && value.Type == VariantValueType.String
            && value.GetString() is { Length: > 0 } text
            ? text
            : null;

    private static string? PathOption(Dictionary<string, VariantValue> options, string key) =>
        options.TryGetValue(key, out VariantValue value) && IsByteArray(value)
            && DecodePath(value.GetArray<byte>()) is { Length: > 0 } path
            ? path
            : null;

    private static bool IsByteArray(VariantValue value) =>
        value.Type == VariantValueType.Array && value.ItemType == VariantValueType.Byte;

    private static VariantValue[] ReadFilterGroups(Dictionary<string, VariantValue> options) =>
        options.TryGetValue("filters", out VariantValue value) && value.Type == VariantValueType.Array
            ? value.GetArray<VariantValue>()
            : [];

    private static (string Name, string[] Patterns) ResolveFilter(
        VariantValue group, Func<string, IEnumerable<string>> extensionsForMime)
    {
        string name = group.GetItem(0).GetString();
        VariantValue[] patterns = group.GetItem(1).GetArray<VariantValue>();
        string[] globs =
        [
            .. patterns.Where(p => p.GetItem(0).GetUInt32() == 0).Select(p => p.GetItem(1).GetString()),
            .. patterns.Where(p => p.GetItem(0).GetUInt32() == 1)
                .SelectMany(p => extensionsForMime(p.GetItem(1).GetString()))
                .Select(ext => $"*.{ext}"),
        ];
        return (name, [.. globs.Distinct(StringComparer.Ordinal)]);
    }

    private static int SelectedFilterIndex(
        Dictionary<string, VariantValue> options, (string Name, string[] Patterns)[] filters)
    {
        if (filters.Length == 0 || !options.TryGetValue("current_filter", out VariantValue current)
            || current.Type != VariantValueType.Struct)
            return 0;
        string currentName = current.GetItem(0).GetString();
        int index = Array.FindIndex(filters, group => group.Name == currentName);
        return Math.Max(index, 0);
    }

    private static string[] ReadSaveFileNames(Dictionary<string, VariantValue> options)
    {
        if (!options.TryGetValue("files", out VariantValue value) || value.Type != VariantValueType.Array)
            return [];
        return
        [
            .. value.GetArray<VariantValue>()
                .Where(IsByteArray)
                .Select(item => Path.GetFileName(DecodePath(item.GetArray<byte>())))
                .Where(name => name.Length > 0),
        ];
    }

    private static (string Id, string Value)[] ReadChoiceDefaults(Dictionary<string, VariantValue> options)
    {
        if (!options.TryGetValue("choices", out VariantValue value) || value.Type != VariantValueType.Array)
            return [];
        return
        [
            .. value.GetArray<VariantValue>()
                .Where(choice => choice.Type == VariantValueType.Struct && choice.Count >= 4)
                .Select(choice => (choice.GetItem(0).GetString(), ChoiceDefault(choice))),
        ];
    }

    private static string ChoiceDefault(VariantValue choice)
    {
        string chosen = choice.GetItem(3).GetString();
        if (chosen.Length > 0)
            return chosen;
        VariantValue[] values = choice.GetItem(2).GetArray<VariantValue>();
        return values.Length == 0 ? "false" : values[0].GetItem(0).GetString();
    }

    private static T Try<T>(Func<T> read, T fallback)
    {
        try
        {
            return read();
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidCastException
            or IndexOutOfRangeException or ArgumentException or FormatException)
        {
            return fallback;
        }
    }
}
