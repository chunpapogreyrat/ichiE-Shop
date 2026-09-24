namespace IchiEShop.WebApi.Auth;

/// <summary>
/// Khóa ký JWT là bí mật: KHÔNG nằm trong appsettings.json (khóa cũ đã từng bị commit → coi như đã lộ).
/// Dev: <c>dotnet user-secrets set "Jwt:Key" "&lt;chuỗi ngẫu nhiên ≥ 32 ký tự&gt;" --project src/IchiEShop.WebApi</c>
/// · Production: biến môi trường <c>Jwt__Key</c>. Thiếu/yếu thì API từ chối khởi động thay vì chạy với khóa đoán được.
/// </summary>
public static class JwtKey
{
    public const int MinLength = 32;
    private const string LeakedKeyMarker = "ichiE_Shop_Super_Secret_Dev_Key_2026";

    public static string Require(IConfiguration config)
    {
        var key = config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < MinLength || key.Contains(LeakedKeyMarker))
            throw new InvalidOperationException(
                "Chưa cấu hình 'Jwt:Key' (hoặc khóa quá ngắn / là khóa cũ đã lộ). " +
                "Chạy: dotnet user-secrets set \"Jwt:Key\" \"<chuỗi ngẫu nhiên >= 32 ký tự>\" --project src/IchiEShop.WebApi " +
                "hoặc đặt biến môi trường Jwt__Key.");
        return key;
    }
}
