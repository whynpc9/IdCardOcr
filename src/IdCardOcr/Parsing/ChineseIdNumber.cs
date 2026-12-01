using System.Globalization;

namespace IdCardOcr;

/// <summary>Validation helpers for 18-digit PRC citizen ID numbers (GB 11643-1999).</summary>
public static class ChineseIdNumber
{
    private static readonly int[] Weights = [7, 9, 10, 5, 8, 4, 2, 1, 6, 3, 7, 9, 10, 5, 8, 4, 2];
    private const string CheckChars = "10X98765432";

    /// <summary>Computes the check character for the first 17 digits.</summary>
    public static char ComputeCheckChar(ReadOnlySpan<char> first17)
    {
        if (first17.Length != 17) throw new ArgumentException("Expected 17 digits.", nameof(first17));
        int sum = 0;
        for (int i = 0; i < 17; i++)
        {
            int d = first17[i] - '0';
            if ((uint)d > 9) throw new ArgumentException("Expected 17 digits.", nameof(first17));
            sum += d * Weights[i];
        }
        return CheckChars[sum % 11];
    }

    /// <summary>True when <paramref name="id"/> is 18 chars, has a valid checksum and a real birth date.</summary>
    public static bool IsValid(string? id)
    {
        if (id is null || id.Length != 18) return false;
        for (int i = 0; i < 17; i++) if (!char.IsAsciiDigit(id[i])) return false;
        char last = char.ToUpperInvariant(id[17]);
        if (!char.IsAsciiDigit(last) && last != 'X') return false;
        return ComputeCheckChar(id.AsSpan(0, 17)) == last && TryGetBirthDate(id, out _);
    }

    /// <summary>Birth date encoded in positions 7–14 (YYYYMMDD).</summary>
    public static bool TryGetBirthDate(string id, out DateOnly date) =>
        DateOnly.TryParseExact(id.AsSpan(6, 8), "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    /// <summary>Sex encoded in position 17: odd = 男, even = 女.</summary>
    public static string GetSex(string id) => (id[16] - '0') % 2 == 1 ? "男" : "女";
}
