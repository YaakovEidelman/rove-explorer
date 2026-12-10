using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class IniKeysTests
{
    [Fact]
    public void GettingAKeyReadsOnlyItsOwnSection()
    {
        string text = "[a]\nkey=one\n[b]\nkey = two \n";

        Assert.Equal("two", IniKeys.Get(text, "b", "key"));
        Assert.Null(IniKeys.Get(text, "c", "key"));
    }

    [Fact]
    public void CommentedOutKeysDoNotCount()
    {
        Assert.Null(IniKeys.Get("[a]\n# key=one\n", "a", "key"));
    }

    [Fact]
    public void SettingAnExistingKeyChangesOnlyThatLine()
    {
        string text = "# comment\n[a]\nother=1\nkey=old\n\n[b]\nkey=keep\n";

        Assert.Equal("# comment\n[a]\nother=1\nkey=new\n\n[b]\nkey=keep\n", IniKeys.Set(text, "a", "key", "new"));
    }

    [Fact]
    public void ANewKeyGoesAtTheEndOfItsSectionBeforeTheBlankLine()
    {
        string text = "[a]\nother=1\n\n[b]\nx=y\n";

        Assert.Equal("[a]\nother=1\nkey=v\n\n[b]\nx=y\n", IniKeys.Set(text, "a", "key", "v"));
    }

    [Fact]
    public void AMissingSectionIsAddedAtTheEnd()
    {
        Assert.Equal("[b]\nx=y\n\n[a]\nkey=v\n", IniKeys.Set("[b]\nx=y\n", "a", "key", "v"));
        Assert.Equal("[a]\nkey=v\n", IniKeys.Set("", "a", "key", "v"));
    }

    [Fact]
    public void SettingNullRemovesTheKey()
    {
        Assert.Equal("[a]\nother=1\n", IniKeys.Set("[a]\nkey=v\nother=1\n", "a", "key", null));
    }
}
