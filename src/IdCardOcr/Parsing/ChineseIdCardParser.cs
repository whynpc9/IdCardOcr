using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace IdCardOcr.Parsing;

/// <summary>
/// Turns OCR lines from a Chinese second-generation resident ID card into fields. Works on rows
/// (boxes on the same visual line merged left to right) and is tolerant of labels and values being
/// detected as separate boxes, a value wrapping onto following rows (address), and common digit
/// confusions in the ID number.
/// </summary>
internal static partial class ChineseIdCardParser
{
    private static readonly string[] FrontLabels = ["姓名", "性别", "民族", "出生", "住址", "公民身份号码"];
    private static readonly string[] BackLabels = ["签发机关", "有效期限"];

    [GeneratedRegex(@"[0-9]{17}[0-9X]")]
    private static partial Regex IdNumberRegex();

    [GeneratedRegex(@"(\d{4})年(\d{1,2})月(\d{1,2})日?")]
    private static partial Regex ChineseDateRegex();

    [GeneratedRegex(@"(\d{4})[.\-/]?(\d{2})[.\-/]?(\d{2})-+(长期|\d{4}[.\-/]?\d{2}[.\-/]?\d{2})")]
    private static partial Regex ValidityRegex();

    public static IdCardSide DetectSide(IReadOnlyList<TextLine> lines)
    {
        string all = Normalize(string.Concat(lines.Select(l => l.Text)));
        int front = FrontLabels.Count(all.Contains) + (IdNumberRegex().IsMatch(FixDigits(all)) ? 2 : 0);
        int back = BackLabels.Count(l => all.Contains(l)) * 2
                   + (all.Contains("中华人民共和国") ? 1 : 0)
                   + (ValidityRegex().IsMatch(all) ? 2 : 0);
        if (front == 0 && back == 0) return IdCardSide.Unknown;
        return front >= back ? IdCardSide.Front : IdCardSide.Back;
    }

    public static IdCardFront ParseFront(IReadOnlyList<TextLine> lines)
    {
        List<string> rows = GroupRows(lines);
        Dictionary<string, string> v = Segment(rows, FrontLabels);

        string? id = FindIdNumber(v.GetValueOrDefault("公民身份号码")) ?? FindIdNumber(string.Join("\n", rows));
        bool idValid = ChineseIdNumber.IsValid(id);

        string? name = FirstRow(v.GetValueOrDefault("姓名"));

        string? sex = v.GetValueOrDefault("性别") is { } s && s.FirstOrDefault(c => c is '男' or '女') is char sc and not '\0'
            ? sc.ToString() : null;
        if (sex is null && idValid) sex = ChineseIdNumber.GetSex(id!);

        string? ethnicity = FirstRow(v.GetValueOrDefault("民族"));
        if (ethnicity is not null && ethnicity.EndsWith('族') && ethnicity.Length > 1) ethnicity = ethnicity[..^1];

        DateOnly? birth = null;
        if (v.GetValueOrDefault("出生") is { } b && ChineseDateRegex().Match(FixDigits(b)) is { Success: true } m)
            birth = MakeDate(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value);
        if (idValid && ChineseIdNumber.TryGetBirthDate(id!, out DateOnly fromId)) birth ??= fromId;

        string? address = v.GetValueOrDefault("住址") is { } a ? NullIfEmpty(a.Replace("\n", "")) : null;
        if (address is not null && id is not null) address = NullIfEmpty(address.Replace(id, ""));

        return new IdCardFront
        {
            Name = name,
            Sex = sex,
            Ethnicity = ethnicity,
            BirthDate = birth,
            Address = address,
            IdNumber = id,
            IdNumberValid = idValid,
        };
    }

    public static IdCardBack ParseBack(IReadOnlyList<TextLine> lines)
    {
        List<string> rows = GroupRows(lines);
        Dictionary<string, string> v = Segment(rows, BackLabels);
        string? authority = v.GetValueOrDefault("签发机关") is { } a ? NullIfEmpty(a.Replace("\n", "")) : null;

        string validity = FixDigits(v.GetValueOrDefault("有效期限") ?? string.Join("", rows));
        DateOnly? from = null, until = null;
        bool longTerm = false;
        if (ValidityRegex().Match(validity.Replace("\n", "")) is { Success: true } m)
        {
            from = MakeDate(m.Groups[1].Value, m.Groups[2].Value, m.Groups[3].Value);
            if (m.Groups[4].Value == "长期") longTerm = true;
            else
            {
                string end = new([.. m.Groups[4].Value.Where(char.IsAsciiDigit)]);
                until = MakeDate(end[..4], end[4..6], end[6..8]);
            }
        }
        return new IdCardBack { IssuingAuthority = authority, ValidFrom = from, ValidUntil = until, IsLongTerm = longTerm };
    }

    /// <summary>Lines more than this many degrees off the card's dominant text direction are ignored (stamps, watermarks).</summary>
    internal const float MaxAngleDeviationDegrees = 12f;

    /// <summary>Lines taller than this multiple of the median line height are ignored (large stamps / watermarks).</summary>
    internal const float MaxHeightRatio = 2f;

    /// <summary>
    /// Deskews lines by the dominant text angle, drops lines strongly off that angle or much taller than
    /// typical (diagonal stamps / watermarks), then merges lines whose vertical extents overlap into rows, ordered top-down then
    /// left-right.
    /// </summary>
    internal static List<string> GroupRows(IReadOnlyList<TextLine> lines)
    {
        if (lines.Count == 0) return [];
        double[] angles = [.. lines.Select(LineAngle)];
        double dominant = WeightedMedian(angles, [.. lines.Select(l => (double)Math.Max(1, l.Text.Length))]);
        double cos = Math.Cos(-dominant), sin = Math.Sin(-dominant);
        double maxDev = MaxAngleDeviationDegrees * Math.PI / 180;

        List<(string text, double left, double top, double bottom)> kept = [];
        for (int i = 0; i < lines.Count; i++)
        {
            if (Math.Abs(AngleDiff(angles[i], dominant)) > maxDev) continue;
            double l = double.MaxValue, r = double.MinValue, t = double.MaxValue, b = double.MinValue;
            foreach (var p in lines[i].Corners)
            {
                double x = p.X * cos - p.Y * sin, y = p.X * sin + p.Y * cos;
                l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y);
            }
            kept.Add((lines[i].Text, l, t, b));
        }

        if (kept.Count > 2)
        {
            double[] heights = [.. kept.Select(k => k.bottom - k.top).Order()];
            double median = heights[heights.Length / 2];
            kept.RemoveAll(k => k.bottom - k.top > MaxHeightRatio * median);
        }

        List<List<(string text, double left, double top, double bottom)>> rows = [];
        foreach (var line in kept.OrderBy(k => (k.top + k.bottom) / 2))
        {
            var row = rows.LastOrDefault();
            if (row is not null)
            {
                double top = row.Average(x => x.top), bottom = row.Average(x => x.bottom);
                double overlap = Math.Min(bottom, line.bottom) - Math.Max(top, line.top);
                if (overlap > 0.5 * Math.Min(bottom - top, line.bottom - line.top)) { row.Add(line); continue; }
            }
            rows.Add([line]);
        }
        return [.. rows.Select(r => Normalize(string.Concat(r.OrderBy(x => x.left).Select(x => x.text))))
                       .Where(r => r.Length > 0)];
    }

    /// <summary>Reading direction of a line: top-left → top-right corner, in radians (y down).</summary>
    private static double LineAngle(TextLine line)
    {
        var a = line.Corners[0]; var b = line.Corners[1];
        return Math.Atan2(b.Y - a.Y, b.X - a.X);
    }

    private static double AngleDiff(double a, double b)
    {
        double d = a - b;
        while (d > Math.PI) d -= 2 * Math.PI;
        while (d < -Math.PI) d += 2 * Math.PI;
        return d;
    }

    private static double WeightedMedian(double[] values, double[] weights)
    {
        int[] order = [.. Enumerable.Range(0, values.Length).OrderBy(i => values[i])];
        double half = weights.Sum() / 2, acc = 0;
        foreach (int i in order)
        {
            acc += weights[i];
            if (acc >= half) return values[i];
        }
        return values[order[^1]];
    }

    /// <summary>
    /// Splits the rows at each label's first occurrence. The value of a label runs to the next label
    /// (rows joined with '\n', so wrapped values stay recoverable).
    /// </summary>
    private static Dictionary<string, string> Segment(List<string> rows, string[] labels)
    {
        string text = string.Join("\n", rows);
        List<(string label, int start)> found = [];
        foreach (string label in labels)
        {
            int i = text.IndexOf(label, StringComparison.Ordinal);
            if (i >= 0) found.Add((label, i));
        }
        found.Sort((a, b) => a.start.CompareTo(b.start));
        Dictionary<string, string> result = [];
        for (int k = 0; k < found.Count; k++)
        {
            int from = found[k].start + found[k].label.Length;
            int to = k + 1 < found.Count ? found[k + 1].start : text.Length;
            if (to < from) continue;
            result[found[k].label] = text[from..to].Trim('\n');
        }
        return result;
    }

    private static string? FindIdNumber(string? text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        string compact = FixDigits(new string([.. text.Where(char.IsAsciiLetterOrDigit)]).ToUpperInvariant());
        string? first = null;
        foreach (Match m in IdNumberRegex().Matches(compact))
        {
            if (ChineseIdNumber.IsValid(m.Value)) return m.Value;
            first ??= m.Value;
        }
        return first;
    }

    /// <summary>Maps letters that OCR commonly confuses with digits, except a trailing X.</summary>
    private static string FixDigits(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char c in s)
            sb.Append(c switch
            {
                'O' or 'o' or 'D' or 'Q' => '0',
                'I' or 'l' or '|' => '1',
                'Z' or 'z' => '2',
                'S' or 's' => '5',
                'B' => '8',
                'x' => 'X',
                _ => c,
            });
        return sb.ToString();
    }

    /// <summary>Full-width → ASCII, strips whitespace and colons, unifies dashes.</summary>
    internal static string Normalize(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (char c in s)
        {
            // full-width ASCII (U+FF01..FF5E) -> ASCII; explicit so it also works in globalization-invariant mode
            char ch = c is >= '\uFF01' and <= '\uFF5E' ? (char)(c - 0xFEE0) : c;
            if (char.IsWhiteSpace(ch) || ch == ':') continue;
            sb.Append(ch is '—' or '–' or '−' or '~' or '～' or '至' ? '-' : ch);
        }
        return sb.ToString();
    }

    private static DateOnly? MakeDate(string y, string m, string d) =>
        DateOnly.TryParseExact($"{y}-{int.Parse(m, CultureInfo.InvariantCulture):00}-{int.Parse(d, CultureInfo.InvariantCulture):00}",
            "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date) ? date : null;

    private static string? FirstRow(string? s) => s is null ? null : NullIfEmpty(s.Split('\n')[0]);

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
