namespace IdCardOcr;

/// <summary>Options for <see cref="IdCardReader"/>.</summary>
public sealed class IdCardReaderOptions
{
    /// <summary>
    /// Reads cards rotated by 90°, 180° or 270°. It runs the 1 MB text-line orientation classifier on
    /// every line, and runs OCR a second time on the turned image when the card is not upright.
    /// Default true. When false, only upright cards are parsed correctly.
    /// </summary>
    public bool AutoRotate { get; init; } = true;

    /// <summary>
    /// Longest image side used for detection, in pixels (32 to 4096, default 960).
    /// Larger images are downscaled. Recognition crops use the original image.
    /// </summary>
    public int DetectionMaxSide { get; init; } = 960;

    /// <summary>Lines recognized in parallel. 0 = automatic (based on processor count).</summary>
    public int MaxParallelLines { get; init; }

    /// <summary>Parse ID-card fields (<see cref="IdCardOcrResult.Front"/> / <see cref="IdCardOcrResult.Back"/>). Default true.</summary>
    public bool ParseFields { get; init; } = true;
}
