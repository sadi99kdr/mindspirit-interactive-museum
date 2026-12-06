using System.Collections.Generic;
using System.Text;

// Joins Arabic letters (Presentation Forms-B) and orders mixed Arabic / English / numbers.
// Plain text only: rich text tags are not supported.
public static class ArabicShaper
{
    // letter -> { first presentation form, number of forms }. Order: isolated, final, initial, medial.
    private static readonly Dictionary<char, int[]> Forms = Build();

    private static Dictionary<char, int[]> Build()
    {
        var d = new Dictionary<char, int[]>();
        int code = 0xFE80;
        int[] counts = { 1,2,2,2,2,4,2,4,2,4,4,4,4,4,2,2,2,2,4,4,4,4,4,4,4,4 }; // U+0621..U+063A
        for (int i = 0; i < counts.Length; i++) { d[(char)(0x0621 + i)] = new[] { code, counts[i] }; code += counts[i]; }
        int[] counts2 = { 4,4,4,4,4,4,4,2,2,4 }; // U+0641..U+064A
        for (int i = 0; i < counts2.Length; i++) { d[(char)(0x0641 + i)] = new[] { code, counts2[i] }; code += counts2[i]; }
        return d;
    }

    private const char Tatweel = '\u0640';

    private static bool IsMark(char c) => (c >= '\u064B' && c <= '\u065F') || c == '\u0670';

    private static bool JoinsNext(char c) => c == Tatweel || (Forms.TryGetValue(c, out var f) && f[1] == 4);

    private static bool JoinsPrevious(char c) => c == Tatweel || (Forms.TryGetValue(c, out var f) && f[1] >= 2);

    public static bool ContainsArabic(string s)
    {
        if (string.IsNullOrEmpty(s))
            return false;

        foreach (char c in s)
        {
            if ((c >= '\u0600' && c <= '\u06FF') ||
                (c >= '\uFB50' && c <= '\uFDFF') ||
                (c >= '\uFE70' && c <= '\uFEFC'))
            {
                return true;
            }
        }

        return false;
    }

    // For TextMeshPro with isRightToLeftText = true (TMP reverses the result when drawing).
    public static string ForRightToLeftTMP(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        var lines = input.Replace("\r", "").Split('\n');
        for (int i = 0; i < lines.Length; i++)
            lines[i] = Order(Shape(lines[i]));
        return string.Join("\n", lines);
    }

    // For legacy UI Text, which draws left to right. Suitable for single-line labels.
    public static string ForLegacyText(string input)
    {
        if (string.IsNullOrEmpty(input)) return input;
        var lines = ForRightToLeftTMP(input).Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            var a = lines[i].ToCharArray();
            System.Array.Reverse(a);
            for (int k = 0; k < a.Length; k++)
            {
                if (!IsMark(a[k])) continue;
                int end = k;
                while (end < a.Length - 1 && IsMark(a[end])) end++;
                System.Array.Reverse(a, k, end - k + 1);
                k = end;
            }
            lines[i] = new string(a);
        }
        return string.Join("\n", lines);
    }

    private static string Shape(string s)
    {
        var o = new StringBuilder(s.Length);
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (!Forms.TryGetValue(c, out var form)) { o.Append(c); continue; }

            int p = i - 1;
            while (p >= 0 && IsMark(s[p])) p--;
            int n = i + 1;
            while (n < s.Length && IsMark(s[n])) n++;

            bool before = p >= 0 && JoinsNext(s[p]) && JoinsPrevious(c);

            // Lam + Alef ligatures
            if (c == '\u0644' && n < s.Length)
            {
                int lig = s[n] == '\u0622' ? 0xFEF5 : s[n] == '\u0623' ? 0xFEF7 :
                          s[n] == '\u0625' ? 0xFEF9 : s[n] == '\u0627' ? 0xFEFB : 0;
                if (lig != 0)
                {
                    o.Append((char)(lig + (before ? 1 : 0)));
                    for (int m = i + 1; m < n; m++) o.Append(s[m]);
                    i = n;
                    continue;
                }
            }

            bool after = n < s.Length && JoinsNext(c) && JoinsPrevious(s[n]);
            int offset = before && after ? 3 : after ? 2 : before ? 1 : 0;
            o.Append((char)(form[0] + offset));
        }
        return o.ToString();
    }

    private static bool IsDigit(char c)
    {
        return char.IsDigit(c);
    }

    private static bool IsLatin(char c) => char.IsLetter(c) && c < '\u0590';

    private static bool IsStrongLtr(char c) => IsDigit(c) || IsLatin(c);

    private static bool IsRtlLetter(char c)
    {
        return !IsDigit(c) &&
               ((c >= '\u0600' && c <= '\u06FF') ||
                (c >= '\uFB50' && c <= '\uFDFF') ||
                (c >= '\uFE70' && c <= '\uFEFC'));
    }

    // Pre-reverses left-to-right runs and swaps brackets in the right-to-left parts.
    private static string Order(string s)
    {
        var o = new StringBuilder(s.Length);
        int i = 0;
        while (i < s.Length)
        {
            if (!IsStrongLtr(s[i])) { o.Append(Mirror(s[i])); i++; continue; }

            int end = i;
            int j = i + 1;
            while (j < s.Length && !IsRtlLetter(s[j]))
            {
                if (IsStrongLtr(s[j]))
                {
                    if (CanMerge(s, end, j)) end = j;
                    else break;
                }
                j++;
            }

            // Keep a trailing percent sign or closing bracket with its run
            if (end + 1 < s.Length && s[end + 1] == '%') end++;
            if (end + 1 < s.Length && s[end + 1] == ')' && s.IndexOf('(', i, end - i + 1) >= 0) end++;

            for (int k = end; k >= i; k--) o.Append(s[k]);
            i = end + 1;
        }
        return o.ToString();
    }

    // Two numbers separated by a spaced dash stay separate, so a year range reads right to left.
    private static bool CanMerge(string s, int a, int b)
    {
        if (b == a + 1 || IsLatin(s[a]) || IsLatin(s[b])) return true;
        string gap = s.Substring(a + 1, b - a - 1);
        return gap.IndexOf(' ') < 0 || gap.IndexOf('/') >= 0;
    }

    private static char Mirror(char c)
    {
        switch (c)
        {
            case '(': return ')';
            case ')': return '(';
            case '[': return ']';
            case ']': return '[';
            case '«': return '»';
            case '»': return '«';
            default: return c;
        }
    }

    public static string ToArabicNumbers(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        string english = "0123456789";
        string arabic = "٠١٢٣٤٥٦٧٨٩";

        for (int i = 0; i < 10; i++)
        {
            text = text.Replace(english[i], arabic[i]);
        }

        return text;
    }
}
