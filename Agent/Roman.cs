using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace EscapeReality.Agent;

public static class Roman
{
    public readonly record struct Hit(int Index, int Length, int Value);

    private static readonly (int Value, string Numeral)[] Map =
    {
        (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"),
        (100, "C"), (90, "XC"), (50, "L"), (40, "XL"),
        (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I")
    };

    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(200);

    private static readonly Regex Canonical = new(
        @"\AM{0,3}(CM|CD|D?C{0,3})(XC|XL|L?X{0,3})(IX|IV|V?I{0,3})\z",
        RegexOptions.CultureInvariant, Timeout);

    private const string Sp = @"[ \t\u00A0\u2009\u202F]";
    private const string Num = @"(?<n>[IVXLCDM]+)(?![\p{L}\p{M}\p{N}_'\u2019])";

    // A keyword, then one numeral. An unspaced dash continues a range
    // (after an em dash, only to a numeral of two or more letters).
    // Plural keywords (and doubled signs) also continue through lists.
    private static readonly Regex Anchored = new(
        @"(?:(?<many>\b(?:Articles|Sections|Amendments|Clauses|Paragraphs|Chapters|Rules|" +
        @"(?:Arts|Secs|Amends|Paras|Chaps)\.)|\u00A7\u00A7|\u00B6\u00B6)|" +
        @"\b(?:Article|Section|Amendment|Clause|Paragraph|Chapter|Rule|" +
        @"(?:Art|Sec|Amend|Para|Chap)\.)|[\u00A7\u00B6])" +
        @"(?:(?<=[.\u00A7\u00B6])" + Sp + "*|" + Sp + "+)" + Num +
        @"(?:(?:[-\u2010-\u2013]|[\u2014\u2015](?=[IVXLCDM]{2}))" + Num +
        @"|(?(many)(?:" + Sp + "*,(?:" + Sp + "*(?:and|or|&))?" + Sp + "*|" +
        Sp + "*&" + Sp + "*|" + Sp + "+(?:and|or|to|through)" + Sp + "+)" + Num + "|(?!)))*",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Compiled,
        Timeout);

    private static readonly Regex IdiomBefore = new(
        @"\bas\s+a\s+\z",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Compiled,
        Timeout);

    private static readonly Regex PronounAfter = new(
        @"\A[ \t]+(?:am|was|were|have|had|will|would|shall|should|can|cannot|could|may|might|must|do|did|don't|didn't|won't|can't|couldn't|wouldn't|shouldn't|agree|agreed|think|thought|believe|believed|propose|proposed|suggest|suggested|recommend|recommended|discussed|prefer|want|need|know|saw|see|find|found|hear|heard|feel|felt|hope|expect|assume|mean|meant|notice|noticed|wrote|said|told|asked|went|came|made|got|keep|kept)\b",
        RegexOptions.CultureInvariant | RegexOptions.Compiled,
        Timeout);

    public static string FromInt(int value)
    {
        if (value < 1 || value > 3999)
            throw new ArgumentOutOfRangeException(nameof(value));

        var sb = new StringBuilder();
        foreach (var (v, numeral) in Map)
            while (value >= v) { sb.Append(numeral); value -= v; }
        return sb.ToString();
    }

    public static int ToInt(string numeral)
    {
        numeral = numeral?.ToUpperInvariant() ?? "";
        if (numeral.Length == 0 || !Canonical.IsMatch(numeral))
            throw new FormatException("Not a canonical Roman numeral.");

        int total = 0, pos = 0;
        foreach (var (v, part) in Map)
            while (string.CompareOrdinal(numeral, pos, part, 0, part.Length) == 0)
            {
                total += v;
                pos += part.Length;
            }
        return total;
    }

    public static bool TryDetect(string text, out IReadOnlyList<Hit> hits,
                                 int min = 1, int max = 3999)
    {
        if (text is null) throw new ArgumentNullException(nameof(text));

        var found = new List<Hit>();
        foreach (Match m in Anchored.Matches(text))
            foreach (System.Text.RegularExpressions.Capture c in m.Groups["n"].Captures)
            {
                var n = c.Value.ToUpperInvariant();
                if (!Canonical.IsMatch(n)) continue; // skip a bad token, keep the list
                if (c.Value == "I" && m.Groups["n"].Captures.Count == 1)
                {
                    if (m.Value.StartsWith("rule", StringComparison.OrdinalIgnoreCase) &&
                        IdiomBefore.IsMatch(text.Substring(0, m.Index)))
                        continue;
                    if (PronounAfter.IsMatch(text.Substring(c.Index + c.Length)))
                        continue;
                }
                int value = ToInt(n);
                if (value >= min && value <= max)
                    found.Add(new Hit(c.Index, c.Length, value));
            }
        hits = found;
        return found.Count > 0;
    }

    public static string Normalize(string text, int min = 1, int max = 3999)
    {
        TryDetect(text, out var hits, min, max);
        var sb = new StringBuilder(text);
        for (int i = hits.Count - 1; i >= 0; i--)
        {
            var h = hits[i];
            sb.Remove(h.Index, h.Length)
              .Insert(h.Index, h.Value.ToString(CultureInfo.InvariantCulture));
        }
        return sb.ToString();
    }
}
