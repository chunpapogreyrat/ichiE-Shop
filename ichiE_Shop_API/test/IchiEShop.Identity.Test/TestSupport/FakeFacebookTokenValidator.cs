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

    /// <param name="email"><c>null</c> = tài khoản Facebook không có email / khách bỏ quyền email.</param>
    public string Issue(string subject, string? email, string? name = "Khách Facebook")
    {
        var token = "fake-facebook-" + Guid.NewGuid().ToString("N");
        _tokens[token] = new FacebookIdentity(subject, email, name);
        return token;
    }

    public Task<FacebookIdentity?> ValidateAsync(string accessToken, CancellationToken ct = default) =>
        Task.FromResult(Enabled && _tokens.TryGetValue(accessToken, out var id) ? id : null);
}
