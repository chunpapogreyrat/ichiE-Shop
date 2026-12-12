using System.Collections.Concurrent;
using IchiEShop.Identity.Application.Interfaces;

namespace IchiEShop.Identity.Test.TestSupport;

/// <summary>
/// Thay bộ kiểm ID token Google trong test API: test "phát" token giả (chuỗi ngẫu nhiên) gắn với một danh tính Google,
/// bộ kiểm trả lại danh tính đó; chuỗi lạ → <c>null</c> như token không hợp lệ. Phần kiểm chữ ký thật nằm ở
/// <c>GoogleTokenValidatorTests</c>.
/// </summary>
public sealed class FakeGoogleTokenValidator : IGoogleTokenValidator
{
    private readonly ConcurrentDictionary<string, GoogleIdentity> _tokens = new();

    public bool Enabled { get; set; } = true;

    public string Issue(string subject, string email, bool emailVerified = true, string? name = "Khách Google",
        string? picture = null)
    {
        var token = "fake-google-" + Guid.NewGuid().ToString("N");
        _tokens[token] = new GoogleIdentity(subject, email, emailVerified, name, picture);
        return token;
    }

    public Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken ct = default) =>
        Task.FromResult(Enabled && _tokens.TryGetValue(idToken, out var id) ? id : null);
}
