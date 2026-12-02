using System.Diagnostics;
using System.Drawing;
using IdCardOcr.Parsing;
using Sdcb.SimdPaddleOCR;

namespace IdCardOcr;

/// <summary>
/// Reads text from Chinese resident ID card photos and scans. Pure managed, CPU only, no native
/// dependencies. Create once and reuse: loading compiles the models. Thread-safe; concurrent
/// <see cref="Read"/> calls are allowed.
/// </summary>
public sealed class IdCardReader : IDisposable
{
    private const string ClassifierResource = "IdCardOcr.Models.cls.onnx";
    private readonly PaddleOcrAll _ocr;
    private readonly IdCardReaderOptions _options;

    public IdCardOcrModel Model { get; }

    public IdCardReader(IdCardOcrModel model, IdCardReaderOptions? options = null)
    {
        Model = model ?? throw new ArgumentNullException(nameof(model));
        _options = options ?? new IdCardReaderOptions();
        if (_options.DetectionMaxSide is < 32 or > PaddleOcrDetectorOptions.MaxSideLength)
            throw new ArgumentOutOfRangeException(nameof(options),
                $"DetectionMaxSide must be in [32, {PaddleOcrDetectorOptions.MaxSideLength}].");

        using Stream det = model.OpenDetection();
        using Stream rec = model.OpenRecognition();
        using Stream dict = model.OpenDictionary();
        using Stream? cls = _options.AutoRotate
            ? typeof(IdCardReader).Assembly.GetManifestResourceStream(ClassifierResource)
              ?? throw new InvalidOperationException($"Embedded resource '{ClassifierResource}' is missing.")
            : null;

        _ocr = PaddleOcrAll.Load(det, cls, rec, dict, new PaddleOcrOptions
        {
            UseDirectionClassification = _options.AutoRotate,
            LineWorkerCount = _options.MaxParallelLines,
            Detector = new PaddleOcrDetectorOptions { LimitSideLength = _options.DetectionMaxSide, Backend = OcrBackend.Cpu },
            Classifier = new PaddleOcrClassifierOptions { Backend = OcrBackend.Cpu },
            Recognizer = new PaddleOcrRecognizerOptions { Backend = OcrBackend.Cpu },
        });
    }

    /// <summary>Runs OCR on interleaved 8-bit pixels and parses ID card fields.</summary>
    /// <param name="pixels">Top-down rows; at least <c>stride * (height - 1) + width * bpp</c> bytes.</param>
    /// <param name="width">Image width in pixels.</param>
    /// <param name="height">Image height in pixels.</param>
    /// <param name="stride">Bytes per row; 0 means tightly packed.</param>
    /// <param name="format">Pixel layout; default BGR24.</param>
    public IdCardOcrResult Read(ReadOnlySpan<byte> pixels, int width, int height, int stride = 0,
        IdCardPixelFormat format = IdCardPixelFormat.Bgr24)
    {
        long start = Stopwatch.GetTimestamp();
        PaddleOcrLine[] result = Run(pixels, width, height, stride, format);

        // A card that is not upright is read again after rotating the image, so detection and the
        // field parser always see an upright card (see EstimateRotation).
        int rotation = _options.AutoRotate ? EstimateRotation(result) : 0;
        int passes = 1;
        if (rotation != 0)
        {
            passes++;
            int bpp = format is IdCardPixelFormat.Bgra32 or IdCardPixelFormat.Rgba32 ? 4 : 3;
            int srcStride = stride == 0 ? width * bpp : stride;
            result = RunRotated(pixels, width, height, srcStride, bpp, format, rotation);
            // safety net: if the corrected image still reads mostly upside down, the guess was off by 180°
            if (rotation != 180 && FlippedMajority(result))
            {
                rotation = (rotation + 180) % 360;
                passes++;
                result = RunRotated(pixels, width, height, srcStride, bpp, format, rotation);
            }
        }

        TextLine[] linesForParsing = ToLines(result);
        int correction = (360 - rotation) % 360;
        TextLine[] lines = rotation == 0 ? linesForParsing : [.. linesForParsing.Select(l => l with
        {
            // report corners in the caller's image coordinates
            Corners = [.. l.Corners.Select(c => ImageRotation.MapBack(c, width, height, correction))],
        })];

        IdCardSide side = IdCardSide.Unknown;
        IdCardFront? front = null;
        IdCardBack? back = null;
        if (_options.ParseFields)
        {
            side = ChineseIdCardParser.DetectSide(linesForParsing);
            if (side == IdCardSide.Front) front = ChineseIdCardParser.ParseFront(linesForParsing);
            else if (side == IdCardSide.Back) back = ChineseIdCardParser.ParseBack(linesForParsing);
        }
        return new IdCardOcrResult
        {
            Lines = lines,
            Side = side,
            Front = front,
            Back = back,
            Rotation = rotation,
            OcrPasses = passes,
            Elapsed = Stopwatch.GetElapsedTime(start),
        };
    }

    /// <summary>
    /// Clockwise rotation (0/90/180/270) of the card in the image, from the first OCR pass alone.
    /// Most text boxes tall rather than wide means the card is sideways (the pipeline already reads
    /// such boxes by turning them upright). Whether the line orientation classifier then had to
    /// flip most of those lines tells 90° from 270°, and 0° from 180° for wide boxes. Weighted by
    /// text length so short stamps and noise count little.
    /// </summary>
    internal static int EstimateRotation(PaddleOcrLine[] lines)
    {
        int total = lines.Sum(l => l.Text.Length);
        if (total == 0) return 0;
        static bool Tall(PaddleOcrLine l) => l.Box.Height >= 1.5f * l.Box.Width;
        bool sideways = lines.Where(Tall).Sum(l => l.Text.Length) * 2 > total;
        bool flipped = FlippedMajority([.. lines.Where(l => Tall(l) == sideways)]);
        return (sideways, flipped) switch
        {
            (false, false) => 0,
            (false, true) => 180,
            (true, false) => 270,
            (true, true) => 90,
        };
    }

    private static bool FlippedMajority(PaddleOcrLine[] lines) =>
        lines.Where(l => l.AppliedRotationDegrees == 180).Sum(l => l.Text.Length) * 2 > lines.Sum(l => l.Text.Length);

    /// <summary>OCR on the image turned upright, given the card's clockwise <paramref name="rotation"/>.</summary>
    private PaddleOcrLine[] RunRotated(ReadOnlySpan<byte> pixels, int width, int height, int stride, int bpp,
        IdCardPixelFormat format, int rotation)
    {
        var (img, w, h) = ImageRotation.RotateClockwise(pixels, width, height, stride, bpp, (360 - rotation) % 360);
        return Run(img, w, h, 0, format);
    }

    private PaddleOcrLine[] Run(ReadOnlySpan<byte> pixels, int width, int height, int stride, IdCardPixelFormat format) =>
        [.. _ocr.Run(pixels, width, height, stride, (ImagePixelFormat)format).Lines.Where(l => !string.IsNullOrWhiteSpace(l.Text))];

    private static TextLine[] ToLines(PaddleOcrLine[] lines) =>
        [.. lines.Select(l => new TextLine(l.Text, l.RecognitionScore,
            [new(l.Box.X1, l.Box.Y1), new(l.Box.X2, l.Box.Y2), new(l.Box.X3, l.Box.Y3), new(l.Box.X4, l.Box.Y4)]))];

    public void Dispose() => _ocr.Dispose();
}
