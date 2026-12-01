namespace IdCardOcr.Tests;

public class ChineseIdNumberTests
{
    [Theory]
    [InlineData("440304198506150023")]
    [InlineData("110101199001011237")]
    [InlineData("320106197211030016")]
    public void Valid_numbers_pass(string id) => Assert.True(ChineseIdNumber.IsValid(id));

    [Theory]
    [InlineData("11010119900101123X")] // wrong check char (should be 7)
    [InlineData("110101199013011234")] // month 13
    [InlineData("11010119900101123")]  // 17 chars
    [InlineData("1101011990010112A7")]
    [InlineData(null)]
    public void Invalid_numbers_fail(string? id) => Assert.False(ChineseIdNumber.IsValid(id));

    [Fact]
    public void Sex_and_birth_date_are_decoded()
    {
        Assert.Equal("女", ChineseIdNumber.GetSex("440304198506150023"));
        Assert.Equal("男", ChineseIdNumber.GetSex("320106197211030016"));
        Assert.True(ChineseIdNumber.TryGetBirthDate("440304198506150023", out DateOnly d));
        Assert.Equal(new DateOnly(1985, 6, 15), d);
    }
}
