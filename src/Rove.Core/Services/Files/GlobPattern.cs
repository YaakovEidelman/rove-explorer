namespace Rove.Core.Services;

/// <summary>
/// Shell-style file name patterns, as apps pass them to file dialogs: <c>*</c>, <c>?</c>, and
/// bracket classes like <c>[abc]</c>, <c>[a-z]</c> and <c>[!x]</c>. Chrome, for one, writes
/// <c>*.[pP][dD][fF]</c> for "PDF files". Matching ignores case, and a <c>[</c> without a closing
/// <c>]</c> is just a character.
/// </summary>
public static class GlobPattern
{
    public static bool Matches(string pattern, string name)
    {
        ReadOnlySpan<char> p = pattern;
        ReadOnlySpan<char> s = name;
        int pi = 0, si = 0, starAt = -1, starMatched = 0;

        while (si < s.Length)
        {
            if (pi < p.Length)
            {
                char c = p[pi];
                if (c == '*')
                {
                    starAt = pi++;
                    starMatched = si;
                    continue;
                }
                if (c == '?')
                {
                    pi++;
                    si++;
                    continue;
                }
                if (c == '[' && TryMatchClass(p, pi, s[si], out int afterClass, out bool inClass))
                {
                    if (inClass)
                    {
                        pi = afterClass;
                        si++;
                        continue;
                    }
                }
                else if (c == '\\' && pi + 1 < p.Length)
                {
                    if (Same(p[pi + 1], s[si]))
                    {
                        pi += 2;
                        si++;
                        continue;
                    }
                }
                else if (Same(c, s[si]))
                {
                    pi++;
                    si++;
                    continue;
                }
            }

            if (starAt < 0)
                return false;
            pi = starAt + 1;
            si = ++starMatched;
        }

        while (pi < p.Length && p[pi] == '*')
            pi++;
        return pi == p.Length;
    }

    public static bool MatchesAny(IEnumerable<string> patterns, string name) =>
        patterns.Any(pattern => Matches(pattern, name));

    private static bool TryMatchClass(ReadOnlySpan<char> p, int open, char ch, out int after, out bool matched)
    {
        after = open;
        matched = false;
        int i = open + 1;
        bool negate = i < p.Length && (p[i] == '!' || p[i] == '^');
        if (negate)
            i++;

        int first = i;
        bool any = false;
        while (i < p.Length && (p[i] != ']' || i == first))
        {
            char low = p[i];
            char high = low;
            if (i + 2 < p.Length && p[i + 1] == '-' && p[i + 2] != ']')
            {
                high = p[i + 2];
                i += 3;
            }
            else
                i++;

            if (InRange(ch, low, high))
                any = true;
        }
        if (i >= p.Length)
            return false;

        after = i + 1;
        matched = any != negate;
        return true;
    }

    private static bool InRange(char ch, char low, char high)
    {
        char lower = char.ToLowerInvariant(ch);
        char upper = char.ToUpperInvariant(ch);
        return (lower >= low && lower <= high) || (upper >= low && upper <= high);
    }

    private static bool Same(char a, char b) => char.ToLowerInvariant(a) == char.ToLowerInvariant(b);
}
