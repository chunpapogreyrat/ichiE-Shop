using IchiEShop.Application.Interfaces.Repositories;
using IchiEShop.Application.Interfaces.Services;
using IchiEShop.Entity.Models;
using Microsoft.EntityFrameworkCore;

namespace IchiEShop.Services.Services;

/// <summary>
/// Đếm lượt hỏi trợ lý AI trong bảng <c>AssistantUsages</c>. Tăng số bằng một câu UPDATE có điều kiện (<c>Count &lt; hạn mức</c>)
/// nên hai yêu cầu cùng lúc không thể cùng lấy lượt cuối.
/// </summary>
public class AssistantQuota : IAssistantQuota
{
    public const string ShopKey = "shop";
    private const int KeepDays = 7;

    private readonly IUnitOfWork _uow;
    public AssistantQuota(IUnitOfWork uow) => _uow = uow;

    private DbSet<AssistantUsage> Usages => _uow.Repository<AssistantUsage>().Entities;

    public async Task<int> UsedAsync(DateOnly day, string visitorKey) =>
        await Usages.AsNoTracking().Where(x => x.Day == day && x.VisitorKey == visitorKey).Select(x => x.Count).FirstOrDefaultAsync();

    public async Task<AssistantQuotaResult> TakeAsync(DateOnly day, string visitorKey, int visitorLimit, int shopLimit)
    {
        if (!await TryIncrementAsync(day, visitorKey, visitorLimit)) return AssistantQuotaResult.VisitorLimit;
        if (await TryIncrementAsync(day, ShopKey, shopLimit)) return AssistantQuotaResult.Taken;
        await DecrementAsync(day, visitorKey);
        return AssistantQuotaResult.ShopLimit;
    }

    public async Task ReturnAsync(DateOnly day, string visitorKey)
    {
        await DecrementAsync(day, visitorKey);
        await DecrementAsync(day, ShopKey);
    }

    private async Task<bool> TryIncrementAsync(DateOnly day, string key, int limit)
    {
        if (limit <= 0) return false;
        // Vòng sau chỉ chạy khi một yêu cầu khác vừa tạo dòng này trước mình.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var updated = await Usages.Where(x => x.Day == day && x.VisitorKey == key && x.Count < limit)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Count, x => x.Count + 1));
            if (updated > 0) return true;
            // Dòng có thể vừa được tạo sau câu UPDATE ở trên: phải xem số đếm, đừng thấy có dòng là kết luận hết lượt.
            var used = await Usages.Where(x => x.Day == day && x.VisitorKey == key).Select(x => (int?)x.Count).FirstOrDefaultAsync();
            if (used >= limit) return false;
            if (used != null) continue;

            var row = new AssistantUsage { Day = day, VisitorKey = key, Count = 1 };
            try
            {
                await _uow.Repository<AssistantUsage>().InsertAsync(row);
            }
            catch (DbUpdateException)
            {
                Usages.Entry(row).State = EntityState.Detached;
                continue;
            }
            Usages.Entry(row).State = EntityState.Detached;   // từ đây chỉ sửa bằng UPDATE thẳng, bản trong bộ nhớ sẽ cũ

            // Câu đầu tiên của ngày: dọn các ngày cũ, không cần tác vụ nền riêng.
            if (key == ShopKey)
            {
                var oldest = day.AddDays(-KeepDays);
                await Usages.Where(x => x.Day < oldest).ExecuteDeleteAsync();
            }
            return true;
        }
        return false;
    }

    private Task<int> DecrementAsync(DateOnly day, string key) =>
        Usages.Where(x => x.Day == day && x.VisitorKey == key && x.Count > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Count, x => x.Count - 1));
}
