using IchiEShop.Identity.Application.DTOs;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Application.Services;
using IchiEShop.Identity.Domain;
using IchiEShop.Identity.Infrastructure.Persistence;
using IchiEShop.Identity.Test.TestSupport;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace IchiEShop.Identity.Test.Services;

/// <summary>Quên/đặt lại mật khẩu chạy trên UserManager thật (EF InMemory + token provider mặc định), chỉ giả lập việc gửi thư.</summary>
public class AccountRecoveryServiceTests
{
    private const string Email = "collector@ichie.test";
    private const string OldPassword = "Old@1234";
    private const string NewPassword = "New@5678";

    private sealed class Fixture
    {
        public required AccountRecoveryService Service { get; init; }
        public required UserManager<AppUser> Users { get; init; }
        public required CapturingMailSender Mail { get; init; }
        public required ServiceProvider Provider { get; init; }
    }

    private static async Task<Fixture> CreateAsync(bool withPublicUrl = true, string status = "Active")
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection();
        services.AddMemoryCache();
        var dbName = Guid.NewGuid().ToString();
        services.AddDbContext<IdentityServiceDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddIdentityCore<AppUser>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Lockout.MaxFailedAccessAttempts = 5;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<IdentityServiceDbContext>()
            .AddUserStore<AppUserStore>()
            .AddErrorDescriber<VietnameseIdentityErrorDescriber>()
            .AddDefaultTokenProviders();
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = AccountRecoveryService.TokenLifetime);

        var provider = services.BuildServiceProvider();
        var users = provider.GetRequiredService<UserManager<AppUser>>();
        var created = await users.CreateAsync(new AppUser
        {
            UserName = "collector",
            Email = Email,
            FullName = "Collector <b>Test</b>",
            EmailConfirmed = true,
            Status = status,
            CreatedAt = DateTime.UtcNow
        }, OldPassword);
        Assert.True(created.Succeeded, string.Join(" ", created.Errors.Select(e => e.Description)));

        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(withPublicUrl
                ? new Dictionary<string, string?> { ["App:PublicUrl"] = "http://localhost:5200/" }
                : new Dictionary<string, string?>())
            .Build();
        var mail = new CapturingMailSender();
        var service = new AccountRecoveryService(
            users, new DirectAccountTransaction(), mail, provider.GetRequiredService<IMemoryCache>(), config,
            NullLogger<AccountRecoveryService>.Instance);
        return new Fixture { Service = service, Users = users, Mail = mail, Provider = provider };
    }

    /// <summary>Chạy thẳng thay đổi, không giao dịch/sự kiện (EF InMemory không có giao dịch) — phần outbox kiểm ở test tích hợp.</summary>
    private sealed class DirectAccountTransaction : IAccountTransaction
    {
        public async Task RunAsync(Func<Task<AppUser>> change) => await change();
    }

    private static ResetPasswordDto Reset(string email, string token, string password = NewPassword) =>
        new() { Email = email, Token = token, NewPassword = password };

    // ───────────────────────── RequestPasswordResetAsync ─────────────────────────

    [Fact]
    public async Task Request_UnknownEmail_SendsNothingAndDoesNotThrow()
    {
        var f = await CreateAsync();

        await f.Service.RequestPasswordResetAsync("nobody@ichie.test");

        Assert.Empty(f.Mail.Sent);
    }

    [Fact]
    public async Task Request_KnownEmail_SendsOneMailWithLinkToMvcResetPage()
    {
        var f = await CreateAsync();

        await f.Service.RequestPasswordResetAsync("  COLLECTOR@ichie.test ");   // khoảng trắng + hoa/thường không quan trọng

        var mail = Assert.Single(f.Mail.Sent);
        Assert.Equal(Email, mail.To);
        var link = f.Mail.LastLinkTo(Email)!;
        Assert.StartsWith("http://localhost:5200/Auth/ResetPassword?", link);   // dấu "/" thừa cuối PublicUrl được bỏ
        Assert.EndsWith("#forgot", link);
        var (email, token) = CapturingMailSender.ParseLink(link);
        Assert.Equal(Email, email);
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.DoesNotContain("<b>Test</b>", mail.Html);   // tên người dùng được mã hóa HTML
    }

    [Fact]
    public async Task Request_Twice_WithinCooldown_SendsOnlyOnce()
    {
        var f = await CreateAsync();

        await f.Service.RequestPasswordResetAsync(Email);
        await f.Service.RequestPasswordResetAsync(Email);

        Assert.Single(f.Mail.Sent);
    }

    [Fact]
    public async Task Request_LockedAccount_SendsNothing()
    {
        var f = await CreateAsync(status: "Locked");

        await f.Service.RequestPasswordResetAsync(Email);

        Assert.Empty(f.Mail.Sent);
    }

    [Fact]
    public async Task Request_MailSenderFails_IsSwallowedSoResponseDoesNotRevealAccount()
    {
        var f = await CreateAsync();
        f.Mail.Fail = true;

        await f.Service.RequestPasswordResetAsync(Email);   // không ném

        Assert.Empty(f.Mail.Sent);
    }

    [Fact]
    public async Task Request_MissingPublicUrl_ThrowsForKnownAndUnknownEmailAlike()
    {
        var f = await CreateAsync(withPublicUrl: false);

        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Service.RequestPasswordResetAsync(Email));
        await Assert.ThrowsAsync<InvalidOperationException>(() => f.Service.RequestPasswordResetAsync("nobody@ichie.test"));
    }

    // ───────────────────────── ResetPasswordAsync ─────────────────────────

    [Fact]
    public async Task Reset_WithTokenFromMail_ChangesPassword()
    {
        var f = await CreateAsync();
        await f.Service.RequestPasswordResetAsync(Email);
        var (email, token) = CapturingMailSender.ParseLink(f.Mail.LastLinkTo(Email)!);

        await f.Service.ResetPasswordAsync(Reset(email, token));

        var user = (await f.Users.FindByEmailAsync(Email))!;
        Assert.True(await f.Users.CheckPasswordAsync(user, NewPassword));
        Assert.False(await f.Users.CheckPasswordAsync(user, OldPassword));
    }

    [Fact]
    public async Task Reset_TokenIsSingleUse()
    {
        var f = await CreateAsync();
        await f.Service.RequestPasswordResetAsync(Email);
        var (email, token) = CapturingMailSender.ParseLink(f.Mail.LastLinkTo(Email)!);
        await f.Service.ResetPasswordAsync(Reset(email, token));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(email, token, "Third@9999")));

        Assert.Equal(AccountRecoveryService.InvalidLinkMessage, ex.Message);
        var user = (await f.Users.FindByEmailAsync(Email))!;
        Assert.True(await f.Users.CheckPasswordAsync(user, NewPassword));   // mật khẩu vẫn là bản đặt lần đầu
    }

    [Fact]
    public async Task Reset_WrongToken_IsRejected()
    {
        var f = await CreateAsync();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, "khong-phai-token")));

        Assert.Equal(AccountRecoveryService.InvalidLinkMessage, ex.Message);
        Assert.True(await f.Users.CheckPasswordAsync((await f.Users.FindByEmailAsync(Email))!, OldPassword));
    }

    [Fact]
    public async Task Reset_TokenOfAnotherAccount_IsRejected()
    {
        var f = await CreateAsync();
        await f.Users.CreateAsync(new AppUser { UserName = "other", Email = "other@ichie.test", FullName = "Other", Status = "Active", CreatedAt = DateTime.UtcNow }, OldPassword);
        await f.Service.RequestPasswordResetAsync("other@ichie.test");
        var (_, otherToken) = CapturingMailSender.ParseLink(f.Mail.LastLinkTo("other@ichie.test")!);

        await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, otherToken)));   // token của người khác không đặt lại được tài khoản này

        Assert.True(await f.Users.CheckPasswordAsync((await f.Users.FindByEmailAsync(Email))!, OldPassword));
    }

    [Fact]
    public async Task Reset_UnknownEmail_GivesSameMessageAsBadToken()
    {
        var f = await CreateAsync();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset("nobody@ichie.test", "x")));

        Assert.Equal(AccountRecoveryService.InvalidLinkMessage, ex.Message);
    }

    [Fact]
    public async Task Reset_WeakPassword_IsRejectedButTokenStaysUsable()
    {
        var f = await CreateAsync();
        await f.Service.RequestPasswordResetAsync(Email);
        var (email, token) = CapturingMailSender.ParseLink(f.Mail.LastLinkTo(Email)!);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(email, token, "abcdef")));
        Assert.NotEqual(AccountRecoveryService.InvalidLinkMessage, ex.Message);   // báo lỗi chính sách mật khẩu chứ không phải "liên kết hỏng"
        Assert.Contains("Mật khẩu phải", ex.Message);                              // và bằng tiếng Việt

        await f.Service.ResetPasswordAsync(Reset(email, token));                  // nhập lại mật khẩu mạnh với cùng liên kết → được
        Assert.True(await f.Users.CheckPasswordAsync((await f.Users.FindByEmailAsync(Email))!, NewPassword));
    }

    [Fact]
    public async Task Reset_ClearsLoginLockout()
    {
        var f = await CreateAsync();
        var user = (await f.Users.FindByEmailAsync(Email))!;
        await f.Users.SetLockoutEnabledAsync(user, true);
        await f.Users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(15));
        Assert.True(await f.Users.IsLockedOutAsync(user));
        await f.Service.RequestPasswordResetAsync(Email);
        var (email, token) = CapturingMailSender.ParseLink(f.Mail.LastLinkTo(Email)!);

        await f.Service.ResetPasswordAsync(Reset(email, token));

        Assert.False(await f.Users.IsLockedOutAsync((await f.Users.FindByEmailAsync(Email))!));
    }

    [Fact]
    public async Task Reset_AccountLockedByAdminAfterTokenIssued_IsRejected()
    {
        var f = await CreateAsync();
        await f.Service.RequestPasswordResetAsync(Email);
        var (email, token) = CapturingMailSender.ParseLink(f.Mail.LastLinkTo(Email)!);
        var user = (await f.Users.FindByEmailAsync(Email))!;
        user.Status = "Locked";
        await f.Users.UpdateAsync(user);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(email, token)));

        Assert.Equal(AccountRecoveryService.InvalidLinkMessage, ex.Message);
    }

    [Fact]
    public async Task Mail_StatesTheSameLifetimeAsTheTokenProvider()
    {
        var f = await CreateAsync();

        await f.Service.RequestPasswordResetAsync(Email);

        Assert.Contains($"{(int)AccountRecoveryService.TokenLifetime.TotalMinutes} phút", Assert.Single(f.Mail.Sent).Html);
    }
}
