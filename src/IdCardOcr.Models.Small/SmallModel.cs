namespace IdCardOcr.Models;

/// <summary>
/// PP-OCRv6 small Chinese det (9.9 MB) + rec (21 MB) with an 18,708-entry dictionary.
/// Noticeably more accurate on rare characters, blur and low light; slower than <c>TinyModel</c>.
/// </summary>
public sealed class SmallModel : IdCardOcrModel
{
    public static SmallModel Default { get; } = new();
    private SmallModel() { }
    public override string Name => "PP-OCRv6 small";
    public override Stream OpenDetection() => OpenResource(typeof(SmallModel).Assembly, "IdCardOcr.Models.Small.det.onnx");
    public override Stream OpenRecognition() => OpenResource(typeof(SmallModel).Assembly, "IdCardOcr.Models.Small.rec.onnx");
    public override Stream OpenDictionary() => OpenResource(typeof(SmallModel).Assembly, "IdCardOcr.Models.Small.keys.txt");
}
