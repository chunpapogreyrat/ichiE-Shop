namespace IchiEShop.WebMvc.Helpers;

/// <summary>
/// Đổi thời điểm lưu trong DB (luôn là UTC — CreatedAt/ChangedAt… gán DateTime.UtcNow) sang giờ Việt Nam để hiển thị.
/// Trước đây view in thẳng giá trị UTC nên admin thấy "14:44" cho đơn đặt lúc 21:44.
/// </summary>
public static class VnTime
{
    private static readonly TimeZoneInfo Zone = Resolve();

    private static TimeZoneInfo Resolve()
    {
        foreach (var id in new[] { "Asia/Ho_Chi_Minh", "SE Asia Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.CreateCustomTimeZone("ICT", TimeSpan.FromHours(7), "Giờ Việt Nam", "Giờ Việt Nam");
    }

    public static DateTime ToVn(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public static string Format(DateTime utc, string format = "dd/MM/yyyy HH:mm") => ToVn(utc).ToString(format);

    public static string Format(DateTime? utc, string format = "dd/MM/yyyy HH:mm") => utc.HasValue ? Format(utc.Value, format) : "—";
}
