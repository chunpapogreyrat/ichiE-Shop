using System.Globalization;

namespace IchiEShop.Application.Common;

/// <summary>
/// Văn hóa dùng để IN số tiền cho người dùng: luôn "1.234.567" (dấu chấm phân cách nghìn) như thiết kế và như JS
/// (<c>toLocaleString('vi-VN')</c>), bất kể máy chủ đặt vùng gì (máy en-US in "1,234,567" — R14).
/// Dùng chung cho view MVC (<c>x.ToString("N0", Money.Vi)</c>) lẫn thông báo nghiệp vụ của API (vd mức đơn tối thiểu
/// của coupon) — WebMvc tham chiếu thẳng Application nên đặt ở đây là một nguồn duy nhất.
/// Cố ý chỉ truyền vào lúc định dạng chứ KHÔNG bật RequestLocalization vi-VN cho toàn site: làm vậy model binding
/// sẽ đọc form theo vi-VN, ô số "12.5" thành 125 ở các form admin.
/// </summary>
public static class Money
{
    public static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
}
