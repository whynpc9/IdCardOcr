# Upstream sources

IdCardOcr is a minimal extraction of SimdPaddleOCR for ID-card OCR, CPU only.

| Part | Upstream | Commit |
|---|---|---|
| `src/IdCardOcr/Pipeline/` | sdcb/SimdPaddleOCR `src/Sdcb.SimdPaddleOCR` | `cdf9c0dc46348630938f5519e500910f456d6fb9` (3.0.0-preview.1) |
| `src/IdCardOcr/Engine/` | sdcb/SimdOnnx `src/Sdcb.SimdOnnx` (`Onnx`, `Engine`, `Kernels`, `Imaging`, `Decoding`) | `278f363` (submodule pin of the commit above) |
| `models/` | SimdPaddleOCR `models/` (tiny/small det+rec+dict, cls) | same |

Upstream namespaces (`Sdcb.SimdPaddleOCR`, `Sdcb.SimdOnnx`) are kept unchanged and every upstream type is
`internal`, so fixes can be diffed and ported file by file.

## What was removed

- GPU backends (SimdOnnx `Backends/Vulkan`, `Backends/Metal`, shaders) and `GpuOcrSession`.
  `OcrSessionFactory` is rewritten to always return the CPU session. The GPU hooks in
  `Engine/Engine/Extensions.cs` and `Engine/Engine/Fusions/{UpHeadOp,SafeDivOp,ChannelShiftOp}.cs` are
  guarded by `#if SIMDONNX_GPU` (never defined) instead of `#if NET`.
- netstandard2.0 target and the engine's `Compatibility/` polyfills (net10.0 only).
- Layout, table, seal, document unwarp / orientation, cubic resize, `Geometry/`, V3 types/options.
- Bidi (right-to-left) reordering (`PaddleOcrBidi`, `PaddleOcrRecognizerOptions.Bidi`).
- Model-provider abstraction (`Sdcb.SimdPaddleOCR.ModelProvider`, `PaddleOcrModelBundle` overloads);
  replaced by `IdCardOcr.IdCardOcrModel`.
- Medium models, examples, benchmarks, build scripts, upstream tests.

## What was kept on purpose

- All CPU ISA tiers: AVX-512, AVX2+FMA, SSE, **ARM64 NEON (AdvSimd)**, `Vector<T>`, scalar.
  Dispatch is by runtime `IsSupported` checks (`Use*` flags in `Engine/Kernels/Nhwc*.cs`,
  `Engine/Decoding/Kernels/MatMul*.cs`).
- The WebAssembly `PackedSimd` tier (3 files): it is referenced inline from shared kernel files;
  it is dead code on x86/ARM and can be removed with small edits to `Nhwc.cs`, `Nhwc.Det.cs`,
  `FusedKernels.cs`, `MatMul.cs` and `MatMul.ArgMax.cs`.
- Upstream environment knobs (`SIMDONNX_THREADS`, `SIMDONNX_NHWC`, ...) are still read by the engine.

## Syncing

Clone upstream with submodules at the new commit, diff the corresponding folders, and re-apply the
edits above (the build fails loudly on anything referencing removed parts).
