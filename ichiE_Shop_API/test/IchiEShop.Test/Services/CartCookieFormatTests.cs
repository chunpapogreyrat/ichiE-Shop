using IchiEShop.Application.Common;
using static IchiEShop.Application.Common.CartCookieFormat;

namespace IchiEShop.Test.Services;

/// <summary>R28: giỏ hàng lưu trong cookie (đã mã hóa ở MVC) — định dạng và làm sạch dữ liệu đọc về từ trình duyệt.</summary>
public class CartCookieFormatTests
{
    [Fact]
    public void RoundTrip_KeepsLinesAndCoupon()
    {
        var state = new State(new[] { new Line(9, null, null, 2), new Line(24, 3, null, 1), new Line(24, null, 7, 1) }, "GUNDAM15");
        var back = Deserialize(Serialize(state));
        Assert.Equal(state.Lines, back.Lines);
        Assert.Equal("GUNDAM15", back.CouponCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("không phải json")]
    [InlineData("{\"l\":\"sai kiểu\"}")]
    public void Garbage_BecomesEmptyCart(string? raw) => Assert.Empty(Deserialize(raw).Lines);

    [Fact]
    public void Sanitizes_QuantityUsedItemsDuplicatesAndBadRows()
    {
        // Trình duyệt có thể gửi bất cứ gì: số lượng âm/khổng lồ, món 2nd nhiều chiếc, dòng trùng, mã sản phẩm 0, mảng thiếu.
        var raw = "{\"l\":[[9,null,null,2147483647],[9,null,null,5],[10,null,null,-3],[11,null,8,4],[0,null,null,1],[12,null]],\"c\":\"  gundam15 \"}";
        var s = Deserialize(raw);

        Assert.Equal(new[] { new Line(9, null, null, InputRules.MaxQuantityPerLine), new Line(11, null, 8, 1) }, s.Lines);
        Assert.Equal("GUNDAM15", s.CouponCode);
    }

    [Fact]
    public void LineCount_Capped()
    {
        var many = new State(Enumerable.Range(1, 80).Select(i => new Line(i, null, null, 1)).ToList(), null);
        Assert.Equal(MaxLines, Deserialize(Serialize(many)).Lines.Count);
        Assert.True(Serialize(many).Length < 2500);   // + mã hóa/base64 vẫn dưới giới hạn 4KB của cookie
    }
}
