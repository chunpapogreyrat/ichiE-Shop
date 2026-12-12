namespace IchiEShop.Entity.Models;

/// <summary>
/// Số câu khách đã hỏi trợ lý AI trong một ngày (giờ Việt Nam). Chỉ giữ số đếm — KHÔNG lưu nội dung câu hỏi.
/// Một dòng riêng có khóa "shop" đếm tổng cả ngày, dùng chặn chi phí gọi AI.
/// </summary>
public class AssistantUsage
{
    public DateOnly Day { get; set; }
    /// <summary>"u:{mã tài khoản}" khi đã đăng nhập, "g:{mã băm của IP}" với khách vãng lai, "shop" cho tổng cả ngày.</summary>
    public string VisitorKey { get; set; } = null!;
    public int Count { get; set; }
}
