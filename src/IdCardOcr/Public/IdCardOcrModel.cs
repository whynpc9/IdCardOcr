using System.Reflection;

namespace IdCardOcr;

/// <summary>
/// A PP-OCRv6 detection + recognition model pair with its character dictionary.
/// Ship one of the model packages (<c>IdCardOcr.Models.Tiny</c> / <c>IdCardOcr.Models.Small</c>)
/// or load your own ONNX files with <see cref="FromFiles"/>.
/// </summary>
public abstract class IdCardOcrModel
{
    /// <summary>Short display name, e.g. "PP-OCRv6 tiny".</summary>
    public abstract string Name { get; }

    /// <summary>Opens the text-detection (DB) ONNX graph. The caller disposes the stream.</summary>
    public abstract Stream OpenDetection();

    /// <summary>Opens the text-recognition (CTC) ONNX graph. The caller disposes the stream.</summary>
    public abstract Stream OpenRecognition();

    /// <summary>Opens the UTF-8 dictionary, one label per line. The caller disposes the stream.</summary>
    public abstract Stream OpenDictionary();

    public override string ToString() => Name;

    /// <summary>Uses the detection graph from <paramref name="detection"/> and both the
    /// recognition graph and its matching dictionary from <paramref name="recognition"/>.</summary>
    public static IdCardOcrModel Combine(IdCardOcrModel detection, IdCardOcrModel recognition)
    {
        ArgumentNullException.ThrowIfNull(detection);
        ArgumentNullException.ThrowIfNull(recognition);
        return new CombinedModel(detection, recognition);
    }

    /// <summary>Uses ONNX/dictionary files on disk.</summary>
    public static IdCardOcrModel FromFiles(string detectionOnnxPath, string recognitionOnnxPath, string dictionaryPath,
        string? name = null) => new FileModel(detectionOnnxPath, recognitionOnnxPath, dictionaryPath,
            name ?? Path.GetFileNameWithoutExtension(recognitionOnnxPath));

    /// <summary>Helper for model packages: opens a manifest resource or throws a clear error.</summary>
    protected static Stream OpenResource(Assembly assembly, string logicalName) =>
        assembly.GetManifestResourceStream(logicalName)
        ?? throw new InvalidOperationException($"Embedded resource '{logicalName}' not found in {assembly.GetName().Name}.");

    private sealed class FileModel(string det, string rec, string dict, string name) : IdCardOcrModel
    {
        public override string Name => name;
        public override Stream OpenDetection() => File.OpenRead(det);
        public override Stream OpenRecognition() => File.OpenRead(rec);
        public override Stream OpenDictionary() => File.OpenRead(dict);
    }

    private sealed class CombinedModel(IdCardOcrModel detection, IdCardOcrModel recognition) : IdCardOcrModel
    {
        public override string Name => $"{detection.Name} (det) + {recognition.Name} (rec)";
        public override Stream OpenDetection() => detection.OpenDetection();
        public override Stream OpenRecognition() => recognition.OpenRecognition();
        public override Stream OpenDictionary() => recognition.OpenDictionary();
    }
}
