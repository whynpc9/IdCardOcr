namespace IdCardOcr.Models;

/// <summary>
/// PP-OCRv6 tiny Chinese det (1.8 MB) + rec (4.5 MB) with a 6,904-entry dictionary.
/// Fastest; good for clean scans and well-lit photos.
/// </summary>
public sealed class TinyModel : IdCardOcrModel
{
    public static TinyModel Default { get; } = new();
    private TinyModel() { }
    public override string Name => "PP-OCRv6 tiny";
    public override Stream OpenDetection() => OpenResource(typeof(TinyModel).Assembly, "IdCardOcr.Models.Tiny.det.onnx");
    public override Stream OpenRecognition() => OpenResource(typeof(TinyModel).Assembly, "IdCardOcr.Models.Tiny.rec.onnx");
    public override Stream OpenDictionary() => OpenResource(typeof(TinyModel).Assembly, "IdCardOcr.Models.Tiny.keys.txt");
}
