namespace IchiEShop.Application.Common;

/// <summary>
/// Quy tắc dữ liệu khách nhập dùng chung cho DTO của API và view-model của MVC — khớp độ dài cột trong
/// <c>IchiEShopDbContext</c> để chuỗi quá dài bị báo lỗi rõ ràng (400) thay vì lỗi lưu CSDL (500).
/// </summary>
public static class InputRules
{
    /// <summary>Số điện thoại: chữ số, dấu +, khoảng trắng, ngoặc, chấm, gạch; 8–20 ký tự (giống Sổ địa chỉ).</summary>
    public const string PhonePattern = @"^[0-9+\s().-]{8,20}$";
    public const string PhoneMessage = "Số điện thoại không hợp lệ.";

    /// <summary>Số lượng tối đa của một dòng hàng (giỏ + đơn) — chặn số lớn bất thường và tràn số khi cộng dồn.</summary>
    public const int MaxQuantityPerLine = 99;

    /// <summary>Kẹp số lượng về [1, <see cref="MaxQuantityPerLine"/>]; tính bằng long để cộng dồn không tràn int.</summary>
    public static int ClampQuantity(long quantity) => (int)Math.Clamp(quantity, 1, MaxQuantityPerLine);
}
