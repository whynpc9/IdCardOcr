namespace Sdcb.SimdPaddleOCR.OnnxSharp;

/// <summary>CPU-only session factory (the upstream GPU backends are not part of IdCardOcr).</summary>
internal static class OcrSessionFactory
{
    internal static IOcrSession Create(CompiledModel compiled, OcrBackend backend)
    {
        _ = backend;
        return new CpuOcrSession(compiled);
    }

    internal static bool IsGpuBackend(OcrBackend backend)
    {
        _ = backend;
        return false;
    }
}
