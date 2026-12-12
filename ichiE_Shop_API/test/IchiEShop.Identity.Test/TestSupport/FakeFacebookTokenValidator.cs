using System.Collections.Concurrent;
using IchiEShop.Identity.Application.Interfaces;

namespace IchiEShop.Identity.Test.TestSupport;

/// <summary>
/// Thay bộ kiểm access token Facebook trong test API: test "phát" token giả gắn với một danh tính Facebook, bộ kiểm trả
/// lại danh tính đó; chuỗi lạ → <c>null</c> như token không hợp lệ. Phần gọi Graph API thật nằm ở
/// <c>FacebookTokenValidatorTests</c>.
/// </summary>
public sealed class FakeFacebookTokenValidator : IFacebookTokenValidator
{
    private readonly ConcurrentDictionary<string, FacebookIdentity> _tokens = new();

    public bool Enabled { get; set; } = true;

    /// <param name="email"><c>null</c> = Facebook không trả email.</param>
    /// <param name="emailGranted">Chỉ có nghĩa khi <paramref name="email"/> null: <c>false</c> = khách bỏ quyền email
    /// (mặc định), <c>true</c> = đã cho quyền nhưng tài khoản Facebook không có email.</param>
    public string Issue(string subject, string? email, string? name = "Khách Facebook", bool emailGranted = false,
        string? picture = null)
    {
        var token = "fake-facebook-" + Guid.NewGuid().ToString("N");
        _tokens[token] = new FacebookIdentity(subject, email, name, EmailGranted: email is not null || emailGranted, PictureUrl: picture);
        return token;
    }

    public Task<FacebookIdentity?> ValidateAsync(string accessToken, CancellationToken ct = default) =>
        Task.FromResult(Enabled && _tokens.TryGetValue(accessToken, out var id) ? id : null);
}
