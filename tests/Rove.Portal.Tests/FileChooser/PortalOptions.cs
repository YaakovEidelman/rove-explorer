using System.Text;
using Tmds.DBus.Protocol;

namespace Rove.Portal.Tests;

/// <summary>Builds the a{sv} options an app sends to the FileChooser portal.</summary>
internal static class PortalOptions
{
    public static VariantValue Glob(string pattern) =>
        VariantValue.Struct(VariantValue.UInt32(0), VariantValue.String(pattern));

    public static VariantValue Mime(string type) =>
        VariantValue.Struct(VariantValue.UInt32(1), VariantValue.String(type));

    public static VariantValue Group(string name, params VariantValue[] patterns) =>
        VariantValue.Struct(VariantValue.String(name), Arr(patterns));

    public static VariantValue Path(string path) => VariantValue.Array(Encoding.UTF8.GetBytes(path + "\0"));

    public static VariantValue Choice(string id, string defaultValue, params string[] options) =>
        VariantValue.Struct(
            VariantValue.String(id),
            VariantValue.String(id),
            VariantValue.ArrayOfVariant(options.Select(o => VariantValue.Struct(VariantValue.String(o), VariantValue.String(o))).ToArray()),
            VariantValue.String(defaultValue));

    public static VariantValue Arr(params VariantValue[] items) => VariantValue.ArrayOfVariant(items);

    public static IEnumerable<string> NoMime(string _) => [];

    public static IEnumerable<string> FakeMime(string type) => type switch
    {
        "image/png" => ["png"],
        "image/*" => ["png", "jpg"],
        _ => [],
    };

    public static FileChooserOptions Read(Dictionary<string, VariantValue> options) =>
        FileChooserOptions.Read(options, FakeMime);

    public static FileChooserHandler.FileChooserCall Call(string member, Dictionary<string, VariantValue> options) =>
        new(member, "/org/freedesktop/portal/desktop/request/1_1/t", "org.example.App", "", "Pick", Read(options));
}
