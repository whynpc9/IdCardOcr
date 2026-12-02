# IdCardOcr

Pure C# OCR for **Chinese resident ID card** (居民身份证) photos and scans. It reads the text lines and parses
the fields on both sides. It is CPU only, has **no native dependencies** and runs on .NET 8 and later
(`IdCardOcr.Imaging` needs .NET 10).

It is a minimal extraction of [SimdPaddleOCR](https://github.com/sdcb/SimdPaddleOCR): PP-OCRv6 models running on
the hand-vectorized managed SimdOnnx engine. See [`UPSTREAM.md`](UPSTREAM.md) for what was kept and removed.

## Packages

| Project | Contents |
|---|---|
| `IdCardOcr` | Core: engine, pipeline, `IdCardReader`, field parser, 1 MB text-line orientation model. No dependencies. |
| `IdCardOcr.Models.Tiny` | PP-OCRv6 tiny det + rec (≈6.3 MB). Fast; fine for clean scans and good photos. |
| `IdCardOcr.Models.Small` | PP-OCRv6 small det + rec (≈31 MB). More robust on blur, glare, low light and rare characters. |
| `IdCardOcr.Imaging` | Optional: decode JPEG/PNG/WebP/... (with EXIF rotation) via Sdcb.SimdCodecs (pure managed, MIT). .NET 10 only. |

## Usage

Install the Tiny model and optional image decoder with the commands below. Both bring in the core library as a dependency. Use `IdCardOcr.Models.Small` for the Small model. If you provide decoded pixels, install only the model package.

```sh
dotnet add package IdCardOcr.Models.Tiny
dotnet add package IdCardOcr.Imaging
```

```csharp
using IdCardOcr;
using IdCardOcr.Models;

using var reader = new IdCardReader(TinyModel.Default);   // or SmallModel.Default; create once, reuse (thread-safe)

IdCardOcrResult r = reader.ReadFile("card.jpg");          // IdCardOcr.Imaging
// or, with your own decoder:  reader.Read(pixels, width, height, stride, IdCardPixelFormat.Bgr24);

if (r.Front is { } f)
    Console.WriteLine($"{f.Name} {f.Sex} {f.Ethnicity} {f.BirthDate} {f.Address} {f.IdNumber} valid={f.IdNumberValid}");
if (r.Back is { } b)
    Console.WriteLine($"{b.IssuingAuthority} {b.ValidFrom}–{(b.IsLongTerm ? "长期" : b.ValidUntil?.ToString())}");

foreach (TextLine line in r.Lines)                         // raw lines, reading order, with quads and confidence
    Console.WriteLine($"{line.Confidence:F2} {line.Text}");
```

`IdCardReaderOptions` lets you turn off rotation handling (`AutoRotate`), change the detector
resolution (`DetectionMaxSide`, default 960), limit parallelism (`MaxParallelLines`) or skip field parsing.

To use Small's recognition dictionary for names while reducing detection time, combine Tiny detection with Small recognition. Using the embedded models requires references to both model packages and ships both complete assemblies. For a file-based deployment, pass Tiny's `det.onnx`, Small's `rec.onnx` and Small's `keys.txt` to `IdCardOcrModel.FromFiles`.

```csharp
var model = IdCardOcrModel.Combine(detection: TinyModel.Default, recognition: SmallModel.Default);
using var reader = new IdCardReader(model);
```

Compare configurations on labeled images from your use case. One synthetic test used five base images, each evaluated as supplied and with six blur, glare or reduced-text-size variants. With a 960 px detection limit, all fields matched on 28/35 images with the hybrid and 30/35 with full Small. On the dim photo with strong added glare, the hybrid missed the birth date and full Small read it correctly. Both read all fields on the five unmodified base images. [Configuration experiment and per-image results](reports/model-config-evidence-2026-12-02.zip)

The CLI defaults to Tiny. Use `--hybrid` for the combination above or `--small` for full Small.

```sh
dotnet run -c Release --project samples/IdCardOcr.Cli -- --hybrid card.jpg
```

### Field parsing

- Boxes on the same visual row are merged after deskewing by the dominant text angle, so labels and values detected as
  separate boxes and tilted photos both work. Address continuation rows are joined.
- Diagonal or oversized overlays (stamps, "样本"/"仅供…使用" watermarks) are ignored for field values.
- The ID number is checked against the GB 11643 checksum (`IdNumberValid`). Common letter/digit confusions are repaired
  (O→0, I/l→1, ...). A missing sex or birth date is filled from a valid ID number.
- Cards rotated by 90°, 180° or 270° are detected and re-read upright (`Rotation`), without an extra model. The
  first pass already reads sideways text by turning tall boxes upright. Most boxes being tall means the card is
  sideways, and whether the line classifier had to flip them tells the direction. A rotated card costs one more OCR
  pass, and a wrong 90°/270° guess is caught by the 180° check after the second pass.
- Not handled: strong tilts between roughly 30° and 60°. Mild tilts (about ±15°) are fine.

## Platforms and performance

- **x86-64**: AVX-512, AVX2+FMA and SSE tiers, chosen at runtime, with a `Vector<T>`/scalar fallback.
- **ARM64**: the upstream NEON kernels are included and CI runs them, but ARM is not yet a supported target.
- Windows, Linux and macOS. No native binaries; trimming/AOT compatible.

Measured on an AVX2 laptop CPU (WSL2), with 1568×1003 synthetic card images and the model already loaded:

| | tiny | small |
|---|---|---|
| model load | ≈0.2 s | ≈0.15–0.3 s |
| front side | ≈70–80 ms | ≈115–130 ms |

### macOS ARM64 benchmark

Apple M4 Max (16 cores), macOS 26.6.2, native ARM64 Release builds. The CLI used the default OCR settings (960 px detection limit, automatic rotation and field parsing) and `tests/data/generated/front_scan.png` (1568×1003 px). JIT used .NET 10.0.12 (SDK 10.0.401), and NativeAOT used .NET 10.0.15 (SDK 10.0.404).

Model load is the median `IdCardReader` constructor time across 10 separate CLI processes per model. For OCR, a separate process reused one reader for 10 warm-up calls and 50 measured calls. `IdCardOcrResult.Elapsed` measures from decoded pixel input through field parsing.

| Mode | Operation | tiny | small |
|---|---|---:|---:|
| JIT | Model load, median | 118 ms | 123.5 ms |
| JIT | Front-side OCR, median | 25.5 ms | 59 ms |
| JIT | Front-side OCR, P95 | 33 ms | 82 ms |
| NativeAOT | Model load, median | 3 ms | 8 ms |
| NativeAOT | Front-side OCR, median | 24 ms | 59 ms |
| NativeAOT | Front-side OCR, P95 | 27 ms | 68 ms |

## Tests

```
dotnet test --project tests/IdCardOcr.Tests -c Release
DOTNET_EnableHWIntrinsic=0 dotnet test --project tests/IdCardOcr.Tests -c Release   # scalar fallback
```

The tests cover parser unit tests and end-to-end runs on synthetic, watermarked, fictional cards in `tests/data/generated`:
a flat scan, an angled photo, a dim photo, the back side, upside down, pixel formats and concurrency.

## License

Apache-2.0. Model and upstream attributions are in [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).
