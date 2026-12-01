using System.Drawing;

namespace IdCardOcr;

/// <summary>One recognized text line.</summary>
/// <param name="Text">Recognized text.</param>
/// <param name="Confidence">Mean CTC confidence in [0, 1].</param>
/// <param name="Corners">Quad in source-image pixels, clockwise starting at the text's top-left corner.</param>
public sealed record TextLine(string Text, float Confidence, IReadOnlyList<PointF> Corners)
{
    public float Left => Corners.Min(p => p.X);
    public float Right => Corners.Max(p => p.X);
    public float Top => Corners.Min(p => p.Y);
    public float Bottom => Corners.Max(p => p.Y);
    public float CenterX => (Left + Right) / 2;
    public float CenterY => (Top + Bottom) / 2;
    public float Height => Bottom - Top;
    public override string ToString() => $"{Text} ({Confidence:P0})";
}

/// <summary>Which side of a Chinese resident ID card the image shows.</summary>
public enum IdCardSide
{
    Unknown = 0,
    /// <summary>Portrait side: name, sex, ethnicity, birth date, address, ID number.</summary>
    Front = 1,
    /// <summary>National-emblem side: issuing authority and validity period.</summary>
    Back = 2,
}

/// <summary>Fields of the portrait side. Any field may be null when it could not be read.</summary>
public sealed record IdCardFront
{
    public string? Name { get; init; }
    /// <summary>"男" or "女".</summary>
    public string? Sex { get; init; }
    public string? Ethnicity { get; init; }
    public DateOnly? BirthDate { get; init; }
    public string? Address { get; init; }
    /// <summary>18-character citizen ID number (公民身份号码), upper-case X.</summary>
    public string? IdNumber { get; init; }
    /// <summary>True when <see cref="IdNumber"/> passes the GB 11643 checksum and has a valid birth date.</summary>
    public bool IdNumberValid { get; init; }
}

/// <summary>Fields of the national-emblem side. Any field may be null when it could not be read.</summary>
public sealed record IdCardBack
{
    /// <summary>签发机关.</summary>
    public string? IssuingAuthority { get; init; }
    public DateOnly? ValidFrom { get; init; }
    /// <summary>Null when <see cref="IsLongTerm"/> is true or the date could not be read.</summary>
    public DateOnly? ValidUntil { get; init; }
    /// <summary>True for "长期" (no expiry).</summary>
    public bool IsLongTerm { get; init; }
}

/// <summary>Result of <see cref="IdCardReader.Read"/>.</summary>
public sealed class IdCardOcrResult
{
    /// <summary>Text lines in reading order. Corners are always in source-image pixel coordinates.</summary>
    public required IReadOnlyList<TextLine> Lines { get; init; }
    public required IdCardSide Side { get; init; }
    /// <summary>Parsed portrait-side fields, or null when <see cref="Side"/> is not <see cref="IdCardSide.Front"/>.</summary>
    public IdCardFront? Front { get; init; }
    /// <summary>Parsed emblem-side fields, or null when <see cref="Side"/> is not <see cref="IdCardSide.Back"/>.</summary>
    public IdCardBack? Back { get; init; }
    /// <summary>
    /// Clockwise rotation of the card in the input image (0, 90, 180 or 270), corrected before
    /// reading. Always 0 when <see cref="IdCardReaderOptions.AutoRotate"/> is off.
    /// </summary>
    public int Rotation { get; init; }
    /// <summary>OCR passes run: 1 for an upright card, 2 after a rotation, 3 if the 180° safety net fired.</summary>
    internal int OcrPasses { get; init; }
    public TimeSpan Elapsed { get; init; }
    /// <summary>All lines joined with '\n'.</summary>
    public string Text => string.Join("\n", Lines.Select(l => l.Text));
}
