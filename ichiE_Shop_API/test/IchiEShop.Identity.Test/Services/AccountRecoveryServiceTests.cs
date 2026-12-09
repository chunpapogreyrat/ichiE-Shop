using IchiEShop.Identity.Application.DTOs;
using IchiEShop.Identity.Application.Interfaces;
using IchiEShop.Identity.Application.Services;
using IchiEShop.Identity.Domain;
using IchiEShop.Identity.Infrastructure.Persistence;
using IchiEShop.Identity.Test.TestSupport;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace IchiEShop.Identity.Test.Services;

/// <summary>
/// Quên mật khẩu bằng mã OTP 6 số qua email, chạy trên UserManager thật (EF InMemory + token provider mặc định),
/// chỉ giả lập việc gửi thư và đồng hồ.
/// </summary>
public class AccountRecoveryServiceTests
{
    private const string Email = "collector@ichie.test";
    private const string OldPassword = "Old@1234";
    private const string NewPassword = "New@5678";

    /// <summary>Đồng hồ giả: tua được để kiểm mã hết hạn.</summary>
    private sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Fixture
    {
        public required AccountRecoveryService Service { get; init; }
        public required UserManager<AppUser> Users { get; init; }
        public required CapturingMailSender Mail { get; init; }
        public required FakeClock Clock { get; init; }
    }

    private static async Task<Fixture> CreateAsync(string status = "Active")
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

        var mail = new CapturingMailSender();
        var clock = new FakeClock();
        var service = new AccountRecoveryService(
            users, new DirectAccountTransaction(), mail, provider.GetRequiredService<IMemoryCache>(),
            NullLogger<AccountRecoveryService>.Instance, clock);
        return new Fixture { Service = service, Users = users, Mail = mail, Clock = clock };
    }

    /// <summary>Chạy thẳng thay đổi, không giao dịch/sự kiện (EF InMemory không có giao dịch) — phần outbox kiểm ở test tích hợp.</summary>
    private sealed class DirectAccountTransaction : IAccountTransaction
    {
        public async Task RunAsync(Func<Task<AppUser>> change) => await change();
    }

    private static ResetPasswordDto Reset(string email, string code, string password = NewPassword) =>
        new() { Email = email, Code = code, NewPassword = password };

    private static async Task<string> RequestCodeAsync(Fixture f, string email = Email)
    {
        await f.Service.RequestPasswordResetAsync(email);
        return f.Mail.LastCodeTo(email) ?? throw new Xunit.Sdk.XunitException("Không thấy mã OTP trong thư");
    }

    private static string WrongCode(string code) => code == "000000" ? "111111" : "000000";

    private async Task<bool> PasswordIs(Fixture f, string password) =>
        await f.Users.CheckPasswordAsync((await f.Users.FindByEmailAsync(Email))!, password);

    // ───────────────────────── RequestPasswordResetAsync ─────────────────────────

    [Fact]
    public async Task Request_UnknownEmail_SendsNothingAndDoesNotThrow()
    {
        var f = await CreateAsync();

        await f.Service.RequestPasswordResetAsync("nobody@ichie.test");

        Assert.Empty(f.Mail.Sent);
    }

    [Fact]
    public async Task Request_KnownEmail_SendsSixDigitCode_NoLink_CodeNotInSubject()
    {
        var f = await CreateAsync();

        await f.Service.RequestPasswordResetAsync("  COLLECTOR@ichie.test ");   // khoảng trắng + hoa/thường không quan trọng

        var mail = Assert.Single(f.Mail.Sent);
        Assert.Equal(Email, mail.To);
        var code = f.Mail.LastCodeTo(Email);
        Assert.Matches(@"^\d{6}$", code);
        Assert.DoesNotContain(code!, mail.Subject);          // tiêu đề hiện trên màn hình khóa → không chứa mã
        Assert.DoesNotContain("token=", mail.Html);          // không còn liên kết đặt lại (chỉ còn liên kết về shop / hỗ trợ)
        Assert.DoesNotContain("ResetPassword", mail.Html);
        Assert.Contains("cid:" + IchiEShop.Mail.MailLayout.LogoCid, mail.Html);   // khung thư chung có logo
        Assert.DoesNotContain("<b>Test</b>", mail.Html);     // tên người dùng được mã hóa HTML
        Assert.Contains($"{(int)AccountRecoveryService.OtpLifetime.TotalMinutes} phút", mail.Html);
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

    // ───────────────────────── ResetPasswordAsync ─────────────────────────

    [Fact]
    public async Task Reset_WithCodeFromMail_ChangesPassword()
    {
        var f = await CreateAsync();
        var code = await RequestCodeAsync(f);

        await f.Service.ResetPasswordAsync(Reset(Email, $" {code} "));   // khoảng trắng quanh mã được bỏ

        Assert.True(await PasswordIs(f, NewPassword));
        Assert.False(await PasswordIs(f, OldPassword));
    }

    [Fact]
    public async Task Reset_CodeIsSingleUse()
    {
        var f = await CreateAsync();
        var code = await RequestCodeAsync(f);
        await f.Service.ResetPasswordAsync(Reset(Email, code));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, code, "Third@9999")));

        Assert.Equal(AccountRecoveryService.InvalidCodeMessage, ex.Message);
        Assert.True(await PasswordIs(f, NewPassword));   // mật khẩu vẫn là bản đặt lần đầu
    }

    [Fact]
    public async Task Reset_WrongCode_IsRejected_AndKeepsOldPassword()
    {
        var f = await CreateAsync();
        var code = await RequestCodeAsync(f);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, WrongCode(code))));

        Assert.Equal(AccountRecoveryService.InvalidCodeMessage, ex.Message);
        Assert.True(await PasswordIs(f, OldPassword));
    }

    [Fact]
    public async Task Reset_TooManyWrongCodes_InvalidatesTheCode_EvenTheRightOne()
    {
        var f = await CreateAsync();
        var code = await RequestCodeAsync(f);

        for (var i = 0; i < AccountRecoveryService.MaxAttempts; i++)
            await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, WrongCode(code))));

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, code)));
        Assert.Equal(AccountRecoveryService.InvalidCodeMessage, ex.Message);   // cùng một thông báo — không lộ gì thêm
        Assert.True(await PasswordIs(f, OldPassword));
    }

    [Fact]
    public async Task Reset_FewerWrongCodesThanLimit_ThenRightCode_Works()
    {
        var f = await CreateAsync();
        var code = await RequestCodeAsync(f);
        for (var i = 0; i < AccountRecoveryService.MaxAttempts - 1; i++)
            await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, WrongCode(code))));

        await f.Service.ResetPasswordAsync(Reset(Email, code));

        Assert.True(await PasswordIs(f, NewPassword));
    }

    [Fact]
    public async Task Reset_ExpiredCode_IsRejected()
    {
        var f = await CreateAsync();
        var code = await RequestCodeAsync(f);
        f.Clock.Now += AccountRecoveryService.OtpLifetime + TimeSpan.FromSeconds(1);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, code)));

        Assert.Equal(AccountRecoveryService.InvalidCodeMessage, ex.Message);
        Assert.True(await PasswordIs(f, OldPassword));
    }

    [Fact]
    public async Task Reset_CodeOfAnotherAccount_IsRejected()
    {
        var f = await CreateAsync();
        await f.Users.CreateAsync(new AppUser { UserName = "other", Email = "other@ichie.test", FullName = "Other", Status = "Active", CreatedAt = DateTime.UtcNow }, OldPassword);
        await f.Service.RequestPasswordResetAsync(Email);                 // tài khoản này cũng có mã đang chờ
        var otherCode = await RequestCodeAsync(f, "other@ichie.test");
        var myCode = f.Mail.LastCodeTo(Email)!;
        if (otherCode == myCode) return;                                  // trùng ngẫu nhiên 1/10^6 — bỏ qua lượt này

        await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, otherCode)));

        Assert.True(await PasswordIs(f, OldPassword));
    }

    [Fact]
    public async Task Reset_UnknownEmail_GivesSameMessageAsWrongCode()
    {
        var f = await CreateAsync();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset("nobody@ichie.test", "123456")));

        Assert.Equal(AccountRecoveryService.InvalidCodeMessage, ex.Message);
    }

    [Fact]
    public async Task Reset_WithoutRequestingCode_IsRejected()
    {
        var f = await CreateAsync();

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, "123456")));

        Assert.Equal(AccountRecoveryService.InvalidCodeMessage, ex.Message);
        Assert.True(await PasswordIs(f, OldPassword));
    }

    [Fact]
    public async Task Reset_WeakPassword_IsRejectedButCodeStaysUsable()
    {
        var f = await CreateAsync();
        var code = await RequestCodeAsync(f);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, code, "abcdef")));
        Assert.NotEqual(AccountRecoveryService.InvalidCodeMessage, ex.Message);   // báo lỗi chính sách mật khẩu chứ không phải "mã sai"
        Assert.Contains("Mật khẩu phải", ex.Message);                              // và bằng tiếng Việt

        await f.Service.ResetPasswordAsync(Reset(Email, code));                   // nhập lại mật khẩu mạnh với cùng mã → được
        Assert.True(await PasswordIs(f, NewPassword));
    }

    [Fact]
    public async Task Reset_ClearsLoginLockout()
    {
        var f = await CreateAsync();
        var user = (await f.Users.FindByEmailAsync(Email))!;
        await f.Users.SetLockoutEnabledAsync(user, true);
        await f.Users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(15));
        Assert.True(await f.Users.IsLockedOutAsync(user));
        var code = await RequestCodeAsync(f);

        await f.Service.ResetPasswordAsync(Reset(Email, code));

        Assert.False(await f.Users.IsLockedOutAsync((await f.Users.FindByEmailAsync(Email))!));
    }

    // ───────────────────────── Chống đoán mã theo tài khoản ─────────────────────────

    [Fact]
    public async Task Request_MoreThanHourlyCap_StopsSending_UntilTheHourPasses()
    {
        var f = await CreateAsync();
        for (var i = 0; i < AccountRecoveryService.MaxCodesPerHour + 2; i++)
        {
            await f.Service.RequestPasswordResetAsync(Email);
            f.Clock.Now += AccountRecoveryService.ResendCooldown + TimeSpan.FromSeconds(1);   // qua thời gian chờ gửi lại
        }
        Assert.Equal(AccountRecoveryService.MaxCodesPerHour, f.Mail.Sent.Count);           // 2 lần cuối bị bỏ qua (im lặng)

        f.Clock.Now += AccountRecoveryService.CodeWindow;
        await f.Service.RequestPasswordResetAsync(Email);
        Assert.Equal(AccountRecoveryService.MaxCodesPerHour + 1, f.Mail.Sent.Count);
    }

    /// <summary>Sai dồn qua nhiều mã chạm ngưỡng → khóa quên mật khẩu (không gửi mã mới, không đổi được) đến hết 24 giờ.</summary>
    private static async Task FailUntilLockedAsync(Fixture f, string email = Email)
    {
        var guesses = 0;
        while (guesses < AccountRecoveryService.MaxFailedPerDay)
        {
            var code = await RequestCodeAsync(f, email);
            for (var i = 0; i < AccountRecoveryService.MaxAttempts && guesses < AccountRecoveryService.MaxFailedPerDay; i++, guesses++)
                await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(email, WrongCode(code))));
            f.Clock.Now += AccountRecoveryService.ResendCooldown + TimeSpan.FromSeconds(1);
        }
    }

    [Fact]
    public async Task Reset_TooManyFailuresAcrossCodes_LocksRecovery_ThenUnlocksAfterADay()
    {
        var f = await CreateAsync();
        await FailUntilLockedAsync(f);
        var sentBefore = f.Mail.Sent.Count;

        await f.Service.RequestPasswordResetAsync(Email);
        Assert.Equal(sentBefore, f.Mail.Sent.Count);                                         // đang khóa: không gửi mã mới
        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, "123456")));
        Assert.Equal(AccountRecoveryService.InvalidCodeMessage, ex.Message);                 // cùng một thông báo
        Assert.True(await PasswordIs(f, OldPassword));
        var user = (await f.Users.FindByEmailAsync(Email))!;
        Assert.True(await f.Users.CheckPasswordAsync(user, OldPassword));                     // đăng nhập bằng mật khẩu cũ vẫn được

        f.Clock.Now += AccountRecoveryService.FailureWindow;
        var fresh = await RequestCodeAsync(f);
        Assert.Equal(sentBefore + 1, f.Mail.Sent.Count);
        await f.Service.ResetPasswordAsync(Reset(Email, fresh));
        Assert.True(await PasswordIs(f, NewPassword));
    }

    [Fact]
    public async Task Reset_LockIsPerAccount_OtherAccountsUnaffected()
    {
        var f = await CreateAsync();
        await f.Users.CreateAsync(new AppUser { UserName = "other", Email = "other@ichie.test", FullName = "Other", Status = "Active", CreatedAt = DateTime.UtcNow }, OldPassword);
        await FailUntilLockedAsync(f);

        var code = await RequestCodeAsync(f, "other@ichie.test");
        await f.Service.ResetPasswordAsync(Reset("other@ichie.test", code));

        Assert.True(await f.Users.CheckPasswordAsync((await f.Users.FindByEmailAsync("other@ichie.test"))!, NewPassword));
    }

    [Fact]
    public async Task Reset_FailuresBelowDailyLimit_SpreadOverCodes_StillAllowReset()
    {
        var f = await CreateAsync();
        var first = await RequestCodeAsync(f);
        for (var i = 0; i < AccountRecoveryService.MaxAttempts; i++)                          // hủy mã thứ nhất (5 lần sai)
            await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, WrongCode(first))));
        f.Clock.Now += AccountRecoveryService.ResendCooldown + TimeSpan.FromSeconds(1);
        var second = await RequestCodeAsync(f);
        for (var i = 0; i < AccountRecoveryService.MaxFailedPerDay - AccountRecoveryService.MaxAttempts - 1; i++)   // tổng 9 < 10
            await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, WrongCode(second))));

        await f.Service.ResetPasswordAsync(Reset(Email, second));

        Assert.True(await PasswordIs(f, NewPassword));
    }

    [Fact]
    public async Task Reset_AccountLockedByAdminAfterCodeIssued_IsRejected()
    {
        var f = await CreateAsync();
        var code = await RequestCodeAsync(f);
        var user = (await f.Users.FindByEmailAsync(Email))!;
        user.Status = "Locked";
        await f.Users.UpdateAsync(user);

        var ex = await Assert.ThrowsAsync<BusinessException>(() => f.Service.ResetPasswordAsync(Reset(Email, code)));

        Assert.Equal(AccountRecoveryService.InvalidCodeMessage, ex.Message);
    }
}
