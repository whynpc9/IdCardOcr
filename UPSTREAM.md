# 上游来源

IdCardOcr 从 SimdPaddleOCR 提取居民身份证 OCR 所需的组件，仅使用 CPU 推理。

| 组件 | 上游来源 | 提交 |
|---|---|---|
| `src/IdCardOcr/Pipeline/` | sdcb/SimdPaddleOCR `src/Sdcb.SimdPaddleOCR` | `cdf9c0dc46348630938f5519e500910f456d6fb9` (3.0.0-preview.1) |
| `src/IdCardOcr/Engine/` | sdcb/SimdOnnx `src/Sdcb.SimdOnnx`（`Onnx`、`Engine`、`Kernels`、`Imaging`、`Decoding`） | `278f363`（上述 SimdPaddleOCR 提交使用的子模块版本） |
| `models/` | SimdPaddleOCR `models/`（tiny 和 small 的检测模型、识别模型和字典，以及文字行方向模型） | 同上方 SimdPaddleOCR 提交 |

从上游引入的源码沿用 `Sdcb.SimdPaddleOCR` 和 `Sdcb.SimdOnnx` 命名空间，类型均为 `internal`，便于逐文件对比和移植修复。

## 模型组合与派生权重

SDK 的 `IdCardOcrModel.Combine` 可以组合两个模型来源。CLI 的 `--hybrid` 使用上表中的 Tiny 检测模型、Small 识别模型和 Small 字典，直接读取两个模型包内的原始资源。检测长边等配置在推理时生效。

2026-12-02 的存储实验以本仓库提交 `6ec4e9a` 的 `models/small/rec.onnx` 为输入。下表的 SHA-256 对应推理引擎实际读取的 FP32 ONNX 字节流。

| 来源与状态 | 识别权重处理 | SHA-256 |
|---|---|---|
| 仓库模型、已发布的 Small 0.1.0 | 上游 FP32 权重 | `5435fd747c9e0efe15a96d0b378d5bd157e9492ed8fd80edf08f30d02fa24634` |
| Mac 与 Legion 独立 worktree 的未发布候选 | 将末层 `linear_8.w_0`（120 × 18,710）舍入到 FP16 精度，再以 FP32 执行 | `4bc69c0a39cce60867538f365af643ec7ddaba0af5207cfe92416ce5ac2ef038` |

Mac 验证了两种分发方式：将舍入值写回标准 FP32 ONNX，或在包内存成两字节 FP16 并在加载时展开。Legion 验证了后者。两种方式展开得到相同的候选识别流。无损压缩和全识别器舍入的实验记录见[双平台模型包实验汇总](reports/model-storage-2026-12-02.md)。

## 移除的组件

- GPU 后端（SimdOnnx 的 `Backends/Vulkan`、`Backends/Metal` 和着色器）及 `GpuOcrSession`。`OcrSessionFactory` 固定返回 CPU 会话。`Engine/Engine/Extensions.cs` 和 `Engine/Engine/Fusions/{UpHeadOp,SafeDivOp,ChannelShiftOp}.cs` 中的 GPU 入口使用条件编译符号 `SIMDONNX_GPU`，该符号在本项目中未定义。
- `netstandard2.0` 目标和引擎原有的 `Compatibility/` 兼容实现。当前核心库分别构建 `net8.0` 和 `net10.0`，两个模型包使用兼容 .NET 8 及以上版本的 `net8.0` 程序集。
- 版面分析、表格识别、印章识别、文档曲面矫正与方向识别、三次插值缩放、`Geometry/`、V3 类型和选项。
- 双向文本重排（`PaddleOcrBidi`、`PaddleOcrRecognizerOptions.Bidi`）。
- 模型提供程序抽象（`Sdcb.SimdPaddleOCR.ModelProvider`、`PaddleOcrModelBundle` 相关重载），由 `IdCardOcr.IdCardOcrModel` 代替。
- medium 模型、示例、基准测试、构建脚本及上游测试。

## 保留的组件

- 所有 CPU 实现，包括 AVX-512、AVX2+FMA、SSE、**ARM64 NEON（AdvSimd）**、`Vector<T>` 和标量实现。运行时通过 `IsSupported` 检查选择实现，相关的 `Use*` 标志位于 `Engine/Kernels/Nhwc*.cs` 和 `Engine/Decoding/Kernels/MatMul*.cs`。
- WebAssembly 的 `PackedSimd` 实现（3 个文件）仍被共享内核引用，在 x86 和 ARM 上不会执行。若需移除，可调整 `Nhwc.cs`、`Nhwc.Det.cs`、`FusedKernels.cs`、`MatMul.cs` 和 `MatMul.ArgMax.cs` 中的引用。
- 引擎仍会读取 `SIMDONNX_THREADS`、`SIMDONNX_NHWC` 等上游环境变量。

## 同步上游

克隆上游仓库及其子模块并切换到目标提交，对比对应目录，再重新应用上述改动。若新代码仍引用已移除的组件，构建会报错。
