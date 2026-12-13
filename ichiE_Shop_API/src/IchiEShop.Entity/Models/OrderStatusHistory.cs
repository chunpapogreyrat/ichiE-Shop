namespace IchiEShop.Entity.Models;

public class OrderStatusHistory
{
    public const int NoteMaxLength = 500;

    private string? _note;

    public int Id { get; set; }
    public int OrderId { get; set; }
    public string Status { get; set; } = null!;
    /// <summary>
    /// Ghi chú, tối đa <see cref="NoteMaxLength"/> ký tự. Nhiều nơi ghép thêm câu (lý do hủy, mã giao dịch, tên sản phẩm hết
    /// hàng) nên tự cắt ở đây: ghi chú dài không được phép làm hỏng thao tác chính (hủy đơn, hoàn tiền, ghi nhận thanh toán).
    /// </summary>
    public string? Note
    {
        get => _note;
        set => _note = value is { Length: > NoteMaxLength } ? string.Concat(value.AsSpan(0, NoteMaxLength - 1), "…") : value;
    }
    public bool IsEstimated { get; set; }
    public DateTime? ChangedAt { get; set; }
    public string? ChangedBy { get; set; }
    public Order Order { get; set; } = null!;
}
