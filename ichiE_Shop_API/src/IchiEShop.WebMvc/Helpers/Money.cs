using System.Globalization;

namespace IchiEShop.WebMvc.Helpers;

/// <summary>
/// Văn hóa dùng để IN số tiền ra giao diện: luôn "1.234.567" (dấu chấm phân cách nghìn) như thiết kế và như JS
/// (<c>toLocaleString('vi-VN')</c>), bất kể máy chủ đặt vùng gì (máy en-US in "1,234,567" — R14).
/// Cố ý chỉ truyền vào lúc định dạng (<c>x.ToString("N0", Money.Vi)</c>) chứ KHÔNG bật RequestLocalization vi-VN cho
/// toàn site: làm vậy model binding sẽ đọc form theo vi-VN, ô số "12.5" thành 125 ở các form admin.
/// </summary>
public static class Money
{
    public static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
}
