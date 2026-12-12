namespace IchiEShop.Application.DTOs;

/// <summary>Số liệu tổng quan cho trang Dashboard admin (bám thiết kế: 4 thẻ + hiệu suất danh mục + đơn gần đây).</summary>
public class DashboardSummaryDto
{
    /// <summary>Doanh thu tháng hiện tại (đơn Completed). <c>null</c> khi người gọi không phải Admin.</summary>
    public decimal? RevenueThisMonth { get; set; }
    public int? CompletedOrdersThisMonth { get; set; }

    /// <summary>Đơn đang chờ xử lý (Pending) — "Đơn hàng mới".</summary>
    public int PendingOrders { get; set; }
    /// <summary>Đơn tạo trong ngày hôm nay (theo ngày UTC).</summary>
    public int OrdersToday { get; set; }

    /// <summary>Sản phẩm còn bán (tồn kho &gt; 0, chưa xóa mềm).</summary>
    public int ProductsInStock { get; set; }
    /// <summary>Sản phẩm sắp hết: còn hàng nhưng tồn kho ≤ <see cref="LowStockThreshold"/>.</summary>
    public int LowStockProducts { get; set; }
    public int LowStockThreshold { get; set; }

    public int Customers { get; set; }
    /// <summary>Khách hàng đăng ký trong 30 ngày gần nhất.</summary>
    public int NewCustomers30Days { get; set; }

    public List<CategoryShareDto> CategoryShares { get; set; } = new();
    public List<OrderAdminListDto> RecentOrders { get; set; } = new();
    public NotificationSummaryDto Notifications { get; set; } = new();
}

/// <summary>Tỉ trọng đơn theo nhóm sản phẩm: % đơn (không hủy) có chứa ít nhất một sản phẩm của danh mục.</summary>
public class CategoryShareDto
{
    public int CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Orders { get; set; }
    public int Percent { get; set; }
}

/// <summary>Việc đang chờ admin xử lý — dùng cho chuông thông báo trên topbar.</summary>
public class NotificationSummaryDto
{
    public int PendingOrders { get; set; }
    /// <summary>Đơn đã hủy mà khách đã trả tiền, shop chưa hoàn.</summary>
    public int RefundsDue { get; set; }
    public int NewContacts { get; set; }
    public int PendingPosts { get; set; }
    /// <summary>Bình luận sản phẩm chưa được shop trả lời.</summary>
    public int WaitingComments { get; set; }
    public int PendingConsignments { get; set; }
    public int Total => PendingOrders + RefundsDue + NewContacts + PendingPosts + WaitingComments + PendingConsignments;
}
