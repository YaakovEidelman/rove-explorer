using Rove.Core.Services;
using Xunit;

namespace Rove.Core.Tests;

public class GlobPatternTests
{
    [Theory]
    [InlineData("*", "anything")]
    [InlineData("*.txt", "notes.txt")]
    [InlineData("*.txt", "NOTES.TXT")]
    [InlineData("*.*", "a.b")]
    [InlineData("file?.md", "file1.md")]
    [InlineData("*.[tT][xX][tT]", "notes.txt")]
    [InlineData("*.[tT][xX][tT]", "Notes.TXT")]
    [InlineData("*.[pP][dD][fF]", "report.pdf")]
    [InlineData("img[0-9].png", "img7.png")]
    [InlineData("[!.]*", "visible")]
    [InlineData("[]]x", "]x")]
    [InlineData("a[b", "a[b")]
    [InlineData("*a*b*c", "xxaxxbxxc")]
    [InlineData(@"\*.txt", "*.txt")]
    public void Matching(string pattern, string name) => Assert.True(GlobPattern.Matches(pattern, name));

    [Theory]
    [InlineData("*.txt", "notes.md")]
    [InlineData("*.*", "Makefile")]
    [InlineData("*.[tT][xX][tT]", "notes.md")]
    [InlineData("img[0-9].png", "imgA.png")]
    [InlineData("[!.]*", ".hidden")]
    [InlineData("file?.md", "file.md")]
    [InlineData("*a*b*c", "xxaxxbxx")]
    public void NotMatching(string pattern, string name) => Assert.False(GlobPattern.Matches(pattern, name));
}
