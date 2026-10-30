using System.Reflection;
using IchiEShop.Messaging;
using Microsoft.Data.SqlClient;

namespace IchiEShop.Test.Services;

/// <summary>
/// Chạy migration lúc khởi động có thử lại (rà soát 30/10/2026). Lỗi thật đã gặp: SQL Server báo "khỏe" khi các CSDL
/// người dùng chưa khôi phục xong, EF tưởng CSDL chưa có nên phát lệnh tạo và chết với lỗi 1801 "already exists" —
/// cả 4 service cùng chết một lần khi khởi động lại cụm Docker.
/// </summary>
public class DatabaseStartupTests
{
    private static readonly Func<int, TimeSpan> NoDelay = _ => TimeSpan.Zero;

    /// <summary>Tạo SqlException thật với mã lỗi mong muốn (hàm dựng là internal nên phải dùng reflection).</summary>
    private static SqlException? MakeSqlException(int number)
    {
        var errorCtor = typeof(SqlError).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
            .FirstOrDefault(c => c.GetParameters().Length >= 7);
        var collectionCtor = typeof(SqlErrorCollection).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        var create = typeof(SqlException).GetMethod("CreateException", BindingFlags.Static | BindingFlags.NonPublic,
            null, new[] { typeof(SqlErrorCollection), typeof(string) }, null);
        if (errorCtor is null || collectionCtor is null || create is null) return null;

        var ps = errorCtor.GetParameters();
        var args = ps.Select(p => p.ParameterType switch
        {
            var t when t == typeof(int) && p.Name == "infoNumber" => (object)number,
            var t when t == typeof(int) => 0,
            var t when t == typeof(byte) => (byte)0,
            var t when t == typeof(string) => "kiem tra",
            var t when t == typeof(uint) => (uint)0,
            var t when t == typeof(Exception) => null!,
            _ => p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType)! : null!,
        }).ToArray();

        var error = errorCtor.Invoke(args);
        var collection = collectionCtor.Invoke(null);
        typeof(SqlErrorCollection).GetMethod("Add", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(collection, new[] { error });
        return (SqlException)create.Invoke(null, new[] { collection, "16.0" })!;
    }

    [Theory]
    [InlineData(1801)]   // Database '...' already exists — CSDL vừa khôi phục xong / bên khác vừa tạo
    [InlineData(4060)]   // Cannot open database
    [InlineData(18401)]  // Máy chủ đang khởi động
    public void SqlException_CsdlChuaSanSang_ThiThuLai(int number)
    {
        var ex = MakeSqlException(number);
        Assert.NotNull(ex);
        Assert.True(DatabaseStartup.IsRetryable(ex));
        Assert.True(DatabaseStartup.IsRetryable(new InvalidOperationException("bọc ngoài", ex)));
    }

    [Fact]
    public void SqlException_LoiThatCuaMigration_ThiKhongThuLai()
    {
        var ex = MakeSqlException(2627);   // vi phạm khóa chính — lỗi thật, thử lại cũng vô ích
        Assert.NotNull(ex);
        Assert.False(DatabaseStartup.IsRetryable(ex));
    }

    [Fact]
    public void LoiKhongPhaiSql_ThiKhongThuLai() =>
        Assert.False(DatabaseStartup.IsRetryable(new InvalidOperationException("thiếu chuỗi kết nối")));

    [Fact]
    public async Task HongVaiLanRoiDuoc_ThiKhongNemLoi()
    {
        var lan = 0;
        await DatabaseStartup.RunWithRetryAsync(
            _ => { lan++; return lan < 3 ? Task.FromException(new Exception("chưa sẵn sàng")) : Task.CompletedTask; },
            _ => true, "test", null, maxAttempts: 5, NoDelay);

        Assert.Equal(3, lan);
    }

    [Fact]
    public async Task LoiKhongDangThuLai_ThiNemNgayLanDau()
    {
        var lan = 0;
        await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseStartup.RunWithRetryAsync(
            _ => { lan++; return Task.FromException(new InvalidOperationException("sai migration")); },
            _ => false, "test", null, maxAttempts: 5, NoDelay));

        Assert.Equal(1, lan);   // không thử lại
    }

    [Fact]
    public async Task HongMai_ThiDungSauDungSoLanChoPhep()
    {
        var lan = 0;
        await Assert.ThrowsAsync<TimeoutException>(() => DatabaseStartup.RunWithRetryAsync(
            _ => { lan++; return Task.FromException(new TimeoutException("hết giờ")); },
            _ => true, "test", null, maxAttempts: 4, NoDelay));

        Assert.Equal(4, lan);
    }

    [Fact]
    public async Task LanDauDaChay_ThiGoiDungMotLan()
    {
        var lan = 0;
        await DatabaseStartup.RunWithRetryAsync(_ => { lan++; return Task.CompletedTask; }, _ => true, "test", null, 5, NoDelay);
        Assert.Equal(1, lan);
    }
}
