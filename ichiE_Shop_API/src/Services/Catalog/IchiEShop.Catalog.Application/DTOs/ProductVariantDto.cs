using System.ComponentModel.DataAnnotations;

namespace IchiEShop.Catalog.Application.DTOs;

/// <summary>Biến thể hàng mới (Phiên bản × Màu). <see cref="EffectivePrice"/> = giá bán thực của biến thể, đã tính
/// phương án "trống thì dùng giá sản phẩm".</summary>
public class ProductVariantDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string? Edition { get; set; }
    public string? Color { get; set; }
    public string Label { get; set; } = null!;
    public string? SKU { get; set; }
    public decimal? Price { get; set; }
    public decimal? SalePrice { get; set; }
    public decimal EffectivePrice { get; set; }
    /// <summary>Giá gạch (giá gốc) khi biến thể đang giảm — null nếu không giảm.</summary>
    public decimal? OldPrice { get; set; }
    public int StockQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; }
    public int Position { get; set; }
}

/// <summary>Body thêm/sửa biến thể (admin). Phải có ít nhất Phiên bản hoặc Màu.</summary>
public class UpsertProductVariantDto
{
    [StringLength(60, ErrorMessage = "Phiên bản không quá 60 ký tự.")]
    public string? Edition { get; set; }

    [StringLength(60, ErrorMessage = "Màu không quá 60 ký tự.")]
    public string? Color { get; set; }

    [StringLength(60, ErrorMessage = "SKU không quá 60 ký tự.")]
    public string? SKU { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "Giá không hợp lệ.")]
    public decimal? Price { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "Giá khuyến mãi không hợp lệ.")]
    public decimal? SalePrice { get; set; }

    [Range(0, 100_000, ErrorMessage = "Tồn kho phải từ 0 đến 100.000.")]
    public int StockQuantity { get; set; }

    [StringLength(255)]
    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; } = true;

    [Range(0, 9999)]
    public int Position { get; set; }
}

/// <summary>Lựa chọn "Hàng cũ" trên trang chi tiết = một món Chợ 2nd đang bán gắn với sản phẩm (1 chiếc, giá riêng).</summary>
public class UsedOptionDto
{
    public int ConsignmentItemId { get; set; }
    public string Condition { get; set; } = null!;
    public string ConditionLabel { get; set; } = null!;
    public decimal Price { get; set; }
    public decimal? OriginalPrice { get; set; }
    public string? Note { get; set; }
    public string? ImageUrl { get; set; }
}
