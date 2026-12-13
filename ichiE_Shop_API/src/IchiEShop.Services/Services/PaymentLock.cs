using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

/// <summary>
/// Giữ chỗ dòng đơn trước khi ghi kết quả thanh toán. Cổng chỉ báo tiền về vài lần, nên lúc đó không được thua khóa lạc quan
/// (RowVersion) của một thao tác khác trên cùng đơn: kho báo giữ hàng, admin đổi trạng thái, khách bấm hủy. Khóa xong mới đọc
/// lại, bên đến sau chờ và thấy đúng dữ liệu mới nhất.
/// </summary>
internal static class PaymentLock
{
    /// <summary>Mở giao dịch CSDL, khóa đơn của <paramref name="txn"/> và đọc lại. Người gọi phải Commit hoặc Rollback.</summary>
    public static async Task BeginWithOrderLockAsync(this IUnitOfWork uow, PaymentTransaction txn)
    {
        await uow.BeginTransactionAsync();
        var db = uow.ApplicationDbContext.DbContext;
        if (db.Database.IsSqlServer())   // CSDL trong bộ nhớ của test không có khóa dòng
            await db.Database.ExecuteSqlAsync($"SELECT Id FROM Orders WITH (UPDLOCK) WHERE Id = {txn.OrderId}");
        await db.Entry(txn).ReloadAsync();
        await db.Entry(txn.Order).ReloadAsync();
    }
}
