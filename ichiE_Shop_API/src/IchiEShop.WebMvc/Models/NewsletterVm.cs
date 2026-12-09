namespace IchiEShop.WebMvc.Models;

/// <summary>Trang kết quả đăng ký / xác nhận / hủy nhận tin.</summary>
public record NewsletterResultVm(string Title, string Message, bool Success);
