using System.Drawing;
using IdCardOcr.Parsing;

namespace IdCardOcr.Tests;

public class ChineseIdCardParserTests
{
    /// <summary>Axis-aligned line, optionally rotated about its top-left corner by <paramref name="deg"/>.</summary>
    private static TextLine L(string text, float x, float y, float w = 300, float h = 40, float deg = 0)
    {
        double a = deg * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a);
        PointF R(float dx, float dy) => new((float)(x + dx * c - dy * s), (float)(y + dx * s + dy * c));
        return new TextLine(text, 1f, [R(0, 0), R(w, 0), R(w, h), R(0, h)]);
    }

    [Fact]
    public void Front_with_separate_label_and_value_boxes_and_wrapped_address()
    {
        TextLine[] lines =
        [
            L("姓名", 50, 50, 80), L("李四", 160, 50, 120),
            L("性别", 50, 110, 80), L("女", 160, 110, 40), L("民族", 300, 110, 80), L("回", 400, 110, 40),
            L("出生", 50, 170, 80), L("1985年6月15日", 160, 170, 260),
            L("住址", 50, 230, 80), L("广东省深圳市福田区", 160, 230, 400),
            L("示例大道8号2栋301", 160, 280, 380),
            L("公民身份号码", 50, 400, 200), L("440304198506150023", 300, 400, 500),
        ];
        Assert.Equal(IdCardSide.Front, ChineseIdCardParser.DetectSide(lines));
        IdCardFront f = ChineseIdCardParser.ParseFront(lines);
        Assert.Equal("李四", f.Name);
        Assert.Equal("女", f.Sex);
        Assert.Equal("回", f.Ethnicity);
        Assert.Equal(new DateOnly(1985, 6, 15), f.BirthDate);
        Assert.Equal("广东省深圳市福田区示例大道8号2栋301", f.Address);
        Assert.Equal("440304198506150023", f.IdNumber);
        Assert.True(f.IdNumberValid);
    }

    [Fact]
    public void Id_number_letter_confusions_are_repaired()
    {
        TextLine[] lines = [L("公民身份号码 44O3O4198506150O23", 50, 400, 800)];
        IdCardFront f = ChineseIdCardParser.ParseFront(lines);
        Assert.Equal("440304198506150023", f.IdNumber);
        Assert.True(f.IdNumberValid);
    }

    [Fact]
    public void Full_width_digits_and_colons_are_normalized()
    {
        TextLine[] lines = [L("姓名：赵六", 50, 50), L("公民身份号码：１１０１０１１９９００１０１１２３７", 50, 400, 800)];
        IdCardFront f = ChineseIdCardParser.ParseFront(lines);
        Assert.Equal("赵六", f.Name);
        Assert.Equal("110101199001011237", f.IdNumber);
        Assert.True(f.IdNumberValid);
    }

    [Fact]
    public void Missing_sex_and_birth_fall_back_to_valid_id_number()
    {
        TextLine[] lines = [L("姓名王五", 50, 50), L("公民身份号码320106197211030016", 50, 400, 800)];
        IdCardFront f = ChineseIdCardParser.ParseFront(lines);
        Assert.Equal("男", f.Sex);
        Assert.Equal(new DateOnly(1972, 11, 3), f.BirthDate);
    }

    [Fact]
    public void Diagonal_and_oversized_watermarks_are_ignored()
    {
        TextLine[] lines =
        [
            L("姓名张三", 50, 50), L("民族汉", 50, 110),
            L("SAMPLE", 200, 140, 400, 120, deg: -30),   // diagonal stamp
            L("住址北京市东城区示例路1号", 50, 230, 500),
            L("样本", 120, 260, 300, 180),               // huge, axis-aligned box
            L("公民身份号码110101199001011237", 50, 400, 800),
        ];
        IdCardFront f = ChineseIdCardParser.ParseFront(lines);
        Assert.Equal("汉", f.Ethnicity);
        Assert.Equal("北京市东城区示例路1号", f.Address);
    }

    [Fact]
    public void Tilted_photo_rows_are_grouped_after_deskew()
    {
        // whole card rotated 15°: same-row boxes have different raw Y
        const float deg = 15;
        double a = deg * Math.PI / 180;
        TextLine At(string t, float cx, float cy, float w) =>
            L(t, (float)(cx * Math.Cos(a) - cy * Math.Sin(a)), (float)(cx * Math.Sin(a) + cy * Math.Cos(a)), w, 40, deg);
        TextLine[] lines =
        [
            At("姓名张三", 300, 50, 200),
            At("性别男", 300, 110, 150), At("民族汉", 700, 110, 150),
            At("公民身份号码110101199001011237", 300, 400, 800),
        ];
        Assert.Equal(["姓名张三", "性别男民族汉", "公民身份号码110101199001011237"], ChineseIdCardParser.GroupRows(lines));
        IdCardFront f = ChineseIdCardParser.ParseFront(lines);
        Assert.Equal("男", f.Sex);
        Assert.Equal("汉", f.Ethnicity);
    }

    [Theory]
    [InlineData("2015.01.01-2035.01.01", 2035)]
    [InlineData("2015.01.01—2035.01.01", 2035)]
    [InlineData("2015.01.01 至 2035.01.01", 2035)]
    public void Back_validity_period(string validity, int untilYear)
    {
        TextLine[] lines =
        [
            L("中华人民共和国", 300, 50), L("居民身份证", 300, 120),
            L("签发机关", 50, 400, 150), L("上海市公安局徐汇分局", 250, 400, 400),
            L("有效期限", 50, 460, 150), L(validity, 250, 460, 400),
        ];
        Assert.Equal(IdCardSide.Back, ChineseIdCardParser.DetectSide(lines));
        IdCardBack b = ChineseIdCardParser.ParseBack(lines);
        Assert.Equal("上海市公安局徐汇分局", b.IssuingAuthority);
        Assert.Equal(new DateOnly(2015, 1, 1), b.ValidFrom);
        Assert.Equal(new DateOnly(untilYear, 1, 1), b.ValidUntil);
        Assert.False(b.IsLongTerm);
    }

    [Fact]
    public void Back_long_term_validity()
    {
        TextLine[] lines = [L("签发机关某市公安局", 50, 400, 400), L("有效期限2010.05.20-长期", 50, 460, 400)];
        IdCardBack b = ChineseIdCardParser.ParseBack(lines);
        Assert.True(b.IsLongTerm);
        Assert.Null(b.ValidUntil);
        Assert.Equal(new DateOnly(2010, 5, 20), b.ValidFrom);
    }

    [Fact]
    public void Unrelated_text_is_unknown_side() =>
        Assert.Equal(IdCardSide.Unknown, ChineseIdCardParser.DetectSide([L("hello world", 0, 0)]));
}
