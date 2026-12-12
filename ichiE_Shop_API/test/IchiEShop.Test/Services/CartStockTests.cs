using IchiEShop.Application.Common;
using IchiEShop.Application.DTOs;

namespace IchiEShop.Test.Services;

/// <summary>Giỏ không nhận quá tồn kho, và giá gạch ngang hiện đúng ở mọi trang (góp ý kiểm thử 12/12/2026).</summary>
public class CartStockTests
{
    [Theory]
    [InlineData(21, 0, 21)]
    [InlineData(21, 20, 1)]
    [InlineData(500, 0, 99)]
    public void AddError_AllowsUpToStock(int stock, int inCart, int adding) =>
        Assert.Null(CartStock.AddError(stock, inCart, adding));

    [Theory]
    [InlineData(21, 0, 99, "Chỉ còn 21 sản phẩm.")]
    [InlineData(21, 21, 1, "Chỉ còn 21 sản phẩm, giỏ của bạn đã có 21.")]
    [InlineData(500, 99, 1, "Mỗi sản phẩm mua tối đa 99 cái, giỏ của bạn đã có 99.")]
    [InlineData(0, 0, 1, "Sản phẩm này tạm hết hàng.")]
    [InlineData(21, 5, int.MaxValue, "Chỉ còn 21 sản phẩm, giỏ của bạn đã có 5.")]   // không tràn int
    public void AddError_BlocksOverStock(int stock, int inCart, int adding, string expected) =>
        Assert.Equal(expected, CartStock.AddError(stock, inCart, adding));

    [Fact]
    public void Price_UsesOldPrice_WhenProductIsOnSaleWithoutSalePrice()
    {
        var p = new ProductDto { Price = 1_999_000m, OldPrice = 2_499_000m, DiscountPercent = 20, ProductStatus = "Sale" };
        Assert.Equal(1_999_000m, ProductPriceView.Current(p));
        Assert.Equal(2_499_000m, ProductPriceView.Old(p));
        Assert.Equal("-20%", ProductPriceView.Badge(p));
    }

    [Fact]
    public void Price_UsesSalePrice_AndComputesPercent()
    {
        var p = new ProductDto { Price = 1_000_000m, SalePrice = 750_000m };
        Assert.Equal(750_000m, ProductPriceView.Current(p));
        Assert.Equal(1_000_000m, ProductPriceView.Old(p));
        Assert.Equal("-25%", ProductPriceView.Badge(p));
    }

    [Fact]
    public void Price_SaleStatusWithoutAnyOldPrice_ShowsNoFakePercent()
    {
        var p = new ProductDto { Price = 1_000_000m, ProductStatus = "Sale" };
        Assert.Null(ProductPriceView.Old(p));
        Assert.Equal("Sale", ProductPriceView.Badge(p));
    }
}
