# Third-party notices

IdCardOcr is released under the Apache License, Version 2.0 ([`LICENSE`](LICENSE)).
It contains code and assets from the following projects.

## SimdPaddleOCR and SimdOnnx (source code)

`src/IdCardOcr/Pipeline/**` is derived from [sdcb/SimdPaddleOCR](https://github.com/sdcb/SimdPaddleOCR),
and `src/IdCardOcr/Engine/**` from [sdcb/SimdOnnx](https://github.com/sdcb/SimdOnnx). Both are
Apache-2.0, Copyright (c) sdcb. Modifications are listed in [`UPSTREAM.md`](UPSTREAM.md).

## PP-OCRv6 and text-line orientation model assets

The ONNX model files and dictionaries in `models/` are the PaddlePaddle ONNX exports redistributed by
SimdPaddleOCR. The upstream model metadata identifies them as Apache-2.0.

Upstream attribution: Copyright (c) 2016 PaddlePaddle Authors. All Rights Reserved.

- <https://github.com/PaddlePaddle/PaddleOCR>
- <https://huggingface.co/PaddlePaddle/PP-OCRv6_tiny_det_onnx>
- <https://huggingface.co/PaddlePaddle/PP-OCRv6_tiny_rec_onnx>
- <https://huggingface.co/PaddlePaddle/PP-OCRv6_small_det_onnx>
- <https://huggingface.co/PaddlePaddle/PP-OCRv6_small_rec_onnx>
- <https://huggingface.co/PaddlePaddle/PP-LCNet_x0_25_textline_ori_onnx>

PaddleOCR and PP-OCR are trademarks of their respective owners; this project is not endorsed by or
affiliated with them.

## Sdcb.SimdCodecs (NuGet dependency of IdCardOcr.Imaging only)

MIT License, <https://github.com/sdcb/SimdCodecs>.

## Test images

`tests/data/generated/*.png` are synthetic images generated for this project with an image model.
All personal data on them is fictional and every image carries a "样本 SAMPLE" watermark.
