namespace IchiEShop.Application.Common;

/// <summary>
/// 34 đơn vị hành chính cấp tỉnh từ 01/07/2025 (Nghị quyết 202/2025/QH15 sắp xếp tỉnh; chính quyền địa phương
/// 2 cấp — bỏ cấp quận/huyện, dưới tỉnh chỉ còn phường/xã/đặc khu). Một nguồn duy nhất cho mọi ô chọn tỉnh
/// (Thanh toán, Sổ địa chỉ). Cột District trong DB giữ lại cho địa chỉ/đơn cũ nhập trước khi đổi, form mới không dùng.
/// </summary>
public static class VietnamProvinces
{
    public static readonly IReadOnlyList<string> All = new[]
    {
        // 6 thành phố trực thuộc trung ương
        "Hà Nội", "TP. Hồ Chí Minh", "Hải Phòng", "Đà Nẵng", "Huế", "Cần Thơ",
        // 28 tỉnh
        "An Giang", "Bắc Ninh", "Cà Mau", "Cao Bằng", "Đắk Lắk", "Điện Biên", "Đồng Nai", "Đồng Tháp",
        "Gia Lai", "Hà Tĩnh", "Hưng Yên", "Khánh Hòa", "Lai Châu", "Lâm Đồng", "Lạng Sơn", "Lào Cai",
        "Nghệ An", "Ninh Bình", "Phú Thọ", "Quảng Ngãi", "Quảng Ninh", "Quảng Trị", "Sơn La", "Tây Ninh",
        "Thái Nguyên", "Thanh Hóa", "Tuyên Quang", "Vĩnh Long"
    };
}
