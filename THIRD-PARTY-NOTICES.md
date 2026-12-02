# 第三方声明

IdCardOcr 按 Apache License, Version 2.0（[许可证原文](LICENSE)）发布，包含下列项目的代码和资源。

## SimdPaddleOCR 和 SimdOnnx 源代码

`src/IdCardOcr/Pipeline/**` 源自 [sdcb/SimdPaddleOCR](https://github.com/sdcb/SimdPaddleOCR)，`src/IdCardOcr/Engine/**` 源自 [sdcb/SimdOnnx](https://github.com/sdcb/SimdOnnx)。两个项目均采用 Apache-2.0 许可证，版权声明为 Copyright (c) sdcb。修改内容见[上游来源说明](UPSTREAM.md)。

## PP-OCRv6 和文字行方向模型资源

`models/` 中的 ONNX 模型文件和字典由 PaddlePaddle 导出，并由 SimdPaddleOCR 再分发。上游模型的元数据标明其采用 Apache-2.0 许可证。

上游版权声明为 Copyright (c) 2016 PaddlePaddle Authors. All Rights Reserved.

- <https://github.com/PaddlePaddle/PaddleOCR>
- <https://huggingface.co/PaddlePaddle/PP-OCRv6_tiny_det_onnx>
- <https://huggingface.co/PaddlePaddle/PP-OCRv6_tiny_rec_onnx>
- <https://huggingface.co/PaddlePaddle/PP-OCRv6_small_det_onnx>
- <https://huggingface.co/PaddlePaddle/PP-OCRv6_small_rec_onnx>
- <https://huggingface.co/PaddlePaddle/PP-LCNet_x0_25_textline_ori_onnx>

PaddleOCR 和 PP-OCR 是各自权利人的商标。本项目未获得权利人背书，也与其无关联。

## Sdcb.SimdCodecs（仅 `IdCardOcr.Imaging` 依赖的 NuGet 包）

该项目采用 MIT 许可证。详见 [sdcb/SimdCodecs](https://github.com/sdcb/SimdCodecs)。

## 测试图片

`tests/data/generated/` 中的证件图均使用虚构信息。扫描、倾斜和暗光样本由图像生成模型制作，带有「样本 SAMPLE」水印；生僻姓名样本 `front_rare_name.png` 由文字排版渲染，标有「合成测试样本」。
