using System.Text;
using IchiEShop.Application.Common;

namespace IchiEShop.Test.Services;

public class CsvBuilderTests
{
    private static string Decode(byte[] bytes) => new UTF8Encoding(false).GetString(bytes.Skip(3).ToArray());

    [Fact]
    public void Build_StartsWithUtf8Bom_KeepsVietnamese_UsesCrLfAndSemicolon()
    {
        var bytes = CsvBuilder.Build(new[] { "Tên", "Giá (đ)" }, new[] { new object?[] { "Nguyễn Văn Khách", 1880000m } });

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3).ToArray());
        Assert.Equal("Tên;Giá (đ)\r\nNguyễn Văn Khách;1880000\r\n", Decode(bytes));
    }

    [Theory]
    [InlineData("=SUM(1+1)", "'=SUM(1+1)")]
    [InlineData("+84909123456", "'+84909123456")]
    [InlineData("-cmd|' /C calc'!A0", "'-cmd|' /C calc'!A0")]
    [InlineData("@HYPERLINK(\"http://evil\")", "\"'@HYPERLINK(\"\"http://evil\"\")\"")]
    public void Cell_NeutralizesFormulaInjectionInText(string input, string expected)
        => Assert.Equal(expected, CsvBuilder.Cell(input));

    [Fact]
    public void Cell_NumbersAreNotGuarded_NegativeStaysNumeric()
    {
        Assert.Equal("-100", CsvBuilder.Cell(-100m));
        Assert.Equal("-5", CsvBuilder.Cell(-5));
        Assert.Equal("12.5", CsvBuilder.Cell(12.5m));   // luôn dấu chấm, không phụ thuộc culture máy chủ
    }

    [Fact]
    public void Cell_QuotesFieldsContainingDelimiterQuoteOrNewline()
    {
        Assert.Equal("\"a;b\"", CsvBuilder.Cell("a;b"));
        Assert.Equal("\"nói \"\"xin chào\"\"\"", CsvBuilder.Cell("nói \"xin chào\""));
        Assert.Equal("\"dòng 1\r\ndòng 2\"", CsvBuilder.Cell("dòng 1\r\ndòng 2"));
        Assert.Equal("bình thường, có dấu phẩy", CsvBuilder.Cell("bình thường, có dấu phẩy"));
    }

    [Fact]
    public void Cell_FormatsNullDateBoolLikeVietnameseSheet()
    {
        Assert.Equal("", CsvBuilder.Cell(null));
        Assert.Equal("24/09/2026 14:05", CsvBuilder.Cell(new DateTime(2026, 9, 24, 14, 5, 0)));
        Assert.Equal("Có", CsvBuilder.Cell(true));
        Assert.Equal("Không", CsvBuilder.Cell(false));
    }

    [Fact]
    public void Build_HeaderIsNotGuarded_ButBodyIs()
    {
        var text = Decode(CsvBuilder.Build(new[] { "-Tiêu đề" }, new[] { new object?[] { "=1+1" } }));

        Assert.Equal("-Tiêu đề\r\n'=1+1\r\n", text);
    }
}
