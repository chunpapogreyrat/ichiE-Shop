namespace IchiEShop.WebMvc.Helpers;

/// <summary>
/// Cách hiển thị trạng thái đơn cho KHÁCH (nhãn, class màu của thiết kế, icon) — một nguồn cho Hồ sơ, Lịch sử đơn,
/// Chi tiết đơn và chatbot tra đơn. Trước đây mỗi view tự có bảng riêng và lệch nhau ("Hoàn tất" / "Đã giao").
/// </summary>
public static class OrderStatusText
{
    public static string Label(string? status) => status switch
    {
        "Pending" => "Chờ xác nhận",
        "Confirmed" => "Đang đóng gói",
        "Delivering" => "Đang giao",
        "Completed" => "Đã giao",
        "Cancelled" => "Đã hủy",
        _ => status ?? string.Empty
    };

    /// <summary>Hậu tố class "pill" của thiết kế order-history.html.</summary>
    public static string Pill(string? status) => status switch
    {
        "Confirmed" => "confirmed",
        "Delivering" => "shipping",
        "Completed" => "done",
        "Cancelled" => "cancelled",
        _ => "pending"
    };

    public static string Icon(string? status) => status switch
    {
        "Pending" => "fa-solid fa-hourglass-half",
        "Delivering" => "fa-solid fa-truck-fast",
        "Completed" => "fa-solid fa-cube",
        "Cancelled" => "fa-solid fa-circle-xmark",
        _ => "fa-solid fa-box"
    };
}
