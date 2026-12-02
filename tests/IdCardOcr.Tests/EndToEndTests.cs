using System.Security.Cryptography;
using IdCardOcr.Models;

namespace IdCardOcr.Tests;

/// <summary>Loads each model once per test class (model compile is the expensive part).</summary>
public sealed class ReaderFixture : IDisposable
{
    public IdCardReader Tiny { get; } = new(TinyModel.Default);
    public IdCardReader Small { get; } = new(SmallModel.Default);
    public IdCardReader Hybrid { get; } = new(IdCardOcrModel.Combine(TinyModel.Default, SmallModel.Default));
    public IdCardReader Get(string model) => model switch
    {
        "tiny" => Tiny,
        "small" => Small,
        "hybrid" => Hybrid,
        _ => throw new ArgumentOutOfRangeException(nameof(model))
    };
    public void Dispose() { Tiny.Dispose(); Small.Dispose(); Hybrid.Dispose(); }
}

/// <summary>
/// Full pipeline on synthetic, watermarked card images (tests/data/generated, fictional data).
/// The sample ID number deliberately has a wrong check character.
/// </summary>
public class EndToEndTests(ReaderFixture fx) : IClassFixture<ReaderFixture>
{
    private static string Data(string name) => Path.Combine(AppContext.BaseDirectory, "data", "generated", name);

    public static TheoryData<string, string> FrontCases => new()
    {
        { "tiny", "front_scan.png" }, { "tiny", "front_photo_angled.png" }, { "tiny", "front_photo_dim.png" },
        { "small", "front_scan.png" }, { "small", "front_photo_angled.png" }, { "small", "front_photo_dim.png" },
        { "hybrid", "front_scan.png" }, { "hybrid", "front_photo_angled.png" }, { "hybrid", "front_photo_dim.png" },
    };

    [Theory, MemberData(nameof(FrontCases))]
    public void Front_fields(string model, string file)
    {
        IdCardOcrResult r = ReadFile(fx.Get(model), Data(file));
        Assert.Equal(IdCardSide.Front, r.Side);
        IdCardFront f = Assert.IsType<IdCardFront>(r.Front);
        Assert.Equal("张三丰", f.Name);
        Assert.Equal("男", f.Sex);
        Assert.Equal("汉", f.Ethnicity);
        Assert.Equal(new DateOnly(1990, 1, 1), f.BirthDate);
        Assert.Equal("北京市东城区示例路100号", f.Address);
        Assert.Equal("11010119900101123X", f.IdNumber);
        Assert.False(f.IdNumberValid);
    }

    [Fact]
    public void Hybrid_reads_rare_name_with_tiny_detection()
    {
        using Stream selected = fx.Hybrid.Model.OpenDetection();
        using Stream tiny = TinyModel.Default.OpenDetection();
        Assert.Equal(SHA256.HashData(tiny), SHA256.HashData(selected));
        IdCardOcrResult result = ReadFile(fx.Hybrid, Data("front_rare_name.png"));
        Assert.Equal("王赟", result.Front?.Name);
    }

    [Theory, InlineData(31), InlineData(4097)]
    public void Detection_limit_is_checked_before_opening_model_files(int side)
    {
        var model = IdCardOcrModel.FromFiles("absent-det.onnx", "absent-rec.onnx", "absent-keys.txt");
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new IdCardReader(model, new IdCardReaderOptions { DetectionMaxSide = side }));
    }

    [Theory, InlineData("tiny"), InlineData("small"), InlineData("hybrid")]
    public void Back_fields(string model)
    {
        IdCardOcrResult r = ReadFile(fx.Get(model), Data("back_scan.png"));
        Assert.Equal(IdCardSide.Back, r.Side);
        IdCardBack b = Assert.IsType<IdCardBack>(r.Back);
        Assert.Equal("北京市公安局东城分局", b.IssuingAuthority);
        Assert.Equal(new DateOnly(2015, 1, 1), b.ValidFrom);
        Assert.Equal(new DateOnly(2035, 1, 1), b.ValidUntil);
    }

    public static TheoryData<string, string, int> RotationCases()
    {
        TheoryData<string, string, int> data = [];
        foreach (string model in new[] { "tiny", "small", "hybrid" })
            foreach (string file in new[] { "front_scan.png", "front_photo_angled.png", "front_photo_dim.png", "back_scan.png" })
                foreach (int deg in new[] { 90, 180, 270 })
                    data.Add(model, file, deg);
        return data;
    }

    /// <summary>The card turned clockwise by 90/180/270° reads exactly like the upright card.</summary>
    [Theory, MemberData(nameof(RotationCases))]
    public void Rotated_card_is_read_like_upright(string model, string file, int clockwise)
    {
        IdCardReader reader = fx.Get(model);
        var (px, w, h) = Decode(Data(file));
        IdCardOcrResult upright = reader.Read(px, w, h);
        var (rpx, rw, rh) = RotateClockwise(px, w, h, clockwise);

        IdCardOcrResult r = reader.Read(rpx, rw, rh);

        Assert.Equal(clockwise, r.Rotation);
        Assert.Equal(2, r.OcrPasses); // the estimate was right; the 180° safety net was not needed
        Assert.Equal(upright.Side, r.Side);
        Assert.Equal(upright.Front, r.Front);
        Assert.Equal(upright.Back, r.Back);

        // corners are reported in the rotated input's coordinates: same place on the card as upright
        TextLine id = r.Lines.First(l => l.Text.Contains("公民身份号码") || l.Text.Contains("签发机关"));
        TextLine idUp = upright.Lines.First(l => l.Text == id.Text);
        var (ex, ey) = RotatePoint(idUp.CenterX, idUp.CenterY, w, h, clockwise);
        Assert.InRange(id.CenterX, ex - 15, ex + 15);
        Assert.InRange(id.CenterY, ey - 15, ey + 15);
    }

    [Fact]
    public void AutoRotate_off_reads_a_single_pass()
    {
        using var reader = new IdCardReader(TinyModel.Default, new IdCardReaderOptions { AutoRotate = false });
        IdCardOcrResult r = ReadFile(reader, Data("front_scan.png"));
        Assert.Equal(0, r.Rotation);
        Assert.Equal(1, r.OcrPasses);
        Assert.Equal("张三丰", r.Front?.Name);
    }

    /// <summary>Test-side rotation (independent of the library's ImageRotation).</summary>
    private static (byte[] px, int w, int h) RotateClockwise(byte[] src, int w, int h, int deg)
    {
        if (deg == 0) return (src, w, h);
        byte[] px = new byte[src.Length];
        int nw = deg == 180 ? w : h, nh = deg == 180 ? h : w;
        for (int y = 0; y < nh; y++)
            for (int x = 0; x < nw; x++)
            {
                // inverse mapping: which source pixel lands at (x, y)
                (int sx, int sy) = deg switch { 90 => (y, h - 1 - x), 180 => (w - 1 - x, h - 1 - y), _ => (w - 1 - y, x) };
                Array.Copy(src, (sy * w + sx) * 3, px, (y * nw + x) * 3, 3);
            }
        return (px, nw, nh);
    }

    private static (float x, float y) RotatePoint(float x, float y, int w, int h, int deg) => deg switch
    {
        90 => (h - y, x),
        180 => (w - x, h - y),
        270 => (y, w - x),
        _ => (x, y),
    };

    [Fact]
    public void Pixel_formats_agree()
    {
        var (bgr, w, h) = Decode(Data("front_scan.png"));
        byte[] rgba = new byte[w * h * 4];
        for (int i = 0, j = 0; i < bgr.Length; i += 3, j += 4)
        { rgba[j] = bgr[i + 2]; rgba[j + 1] = bgr[i + 1]; rgba[j + 2] = bgr[i]; rgba[j + 3] = 255; }
        string a = fx.Tiny.Read(bgr, w, h).Text;
        string b = fx.Tiny.Read(rgba, w, h, 0, IdCardPixelFormat.Rgba32).Text;
        Assert.Equal(a, b);
    }

    [Fact]
    public void Concurrent_reads_are_consistent()
    {
        string expected = ReadFile(fx.Tiny, Data("front_scan.png")).Text;
        string[] results = new string[8];
        Parallel.For(0, results.Length, i => results[i] = ReadFile(fx.Tiny, Data("front_scan.png")).Text);
        Assert.All(results, t => Assert.Equal(expected, t));
    }

    [Fact]
    public void Blank_image_yields_no_lines()
    {
        byte[] white = new byte[640 * 400 * 3];
        Array.Fill(white, (byte)255);
        IdCardOcrResult r = fx.Tiny.Read(white, 640, 400);
        Assert.Empty(r.Lines);
        Assert.Equal(IdCardSide.Unknown, r.Side);
    }

#if NET10_0_OR_GREATER
    // net10: the real file path through IdCardOcr.Imaging (Sdcb.SimdCodecs ships net10.0 only).
    private static IdCardOcrResult ReadFile(IdCardReader reader, string path) => reader.ReadFile(path);

    private static (byte[] px, int w, int h) Decode(string path)
    {
        using var img = Sdcb.SimdCodecs.ImageCodecs.Decode(File.ReadAllBytes(path), Sdcb.SimdCodecs.Abstractions.PixelFormat.Bgr24);
        byte[] px = new byte[img.Width * img.Height * 3];
        for (int y = 0; y < img.Height; y++)
            img.Pixels.Slice(y * img.Stride, img.Width * 3).CopyTo(px.AsSpan(y * img.Width * 3));
        return (px, img.Width, img.Height);
    }
#else
    // net8: no Imaging package; decode the test PNGs with the minimal test-side reader.
    private static IdCardOcrResult ReadFile(IdCardReader reader, string path)
    {
        var (px, w, h) = Decode(path);
        return reader.Read(px, w, h);
    }

    private static (byte[] px, int w, int h) Decode(string path) => TestPng.DecodeBgr24(path);
#endif
}
