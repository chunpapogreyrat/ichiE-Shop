using IchiEShop.Identity.Application.Services;
using IchiEShop.Identity.Test.TestSupport;
using IchiEShop.SharedKernel;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;

namespace IchiEShop.Identity.Test.Services;

/// <summary>Giới hạn gửi / nhập mã xác nhận email khi đăng nhập Facebook không có email (đồng hồ giả).</summary>
public class ExternalEmailOtpServiceTests
{
    private sealed class FakeClock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly CapturingMailSender _mail = new();
    private readonly FakeClock _clock = new();
    private readonly ExternalEmailOtpService _otp;

    public ExternalEmailOtpServiceTests() =>
        _otp = new ExternalEmailOtpService(new MemoryCache(new MemoryCacheOptions()), _mail,
            NullLogger<ExternalEmailOtpService>.Instance, _clock);

    private const string Mail = "khach@ichie.test";
    private static string Wrong(string code) => code == "000000" ? "111111" : "000000";

    private async Task<string> SendAsync(string subject = "fb1", string email = Mail)
    {
        await _otp.SendAsync("Facebook", subject, email);
        return _mail.LastCodeTo(email)!;
    }

    private string VerifyError(string code, string subject = "fb1") =>
        Assert.Throws<BusinessException>(() => _otp.Verify("Facebook", subject, Mail, code)).Message;

    [Fact]
    public async Task Code_WorksUntilConsumed_IgnoresEmailCase_AndExpires()
    {
        var code = await SendAsync();
        _otp.Verify("Facebook", "fb1", " KHACH@ichie.test ", " " + code + " ");
        _otp.Verify("Facebook", "fb1", Mail, code);   // còn bước nhập mật khẩu → mã đúng vẫn giữ
        _otp.Consume("Facebook", "fb1", Mail);
        Assert.Contains("không đúng", VerifyError(code));

        _clock.Now += TimeSpan.FromMinutes(2);
        code = await SendAsync();
        _clock.Now += AccountRecoveryService.OtpLifetime;
        Assert.Contains("hết hạn", VerifyError(code));
    }

    [Fact]
    public async Task Resend_HasCooldownPerEmail_EvenFromAnotherFacebook_AndHourlyCap()
    {
        await SendAsync();
        Assert.Contains("vừa gửi mã", (await Assert.ThrowsAsync<BusinessException>(() => SendAsync("fb2"))).Message);
        for (var i = 2; i <= AccountRecoveryService.MaxCodesPerHour; i++)
        {
            _clock.Now += TimeSpan.FromSeconds(61);
            await SendAsync("fb" + i);   // đổi Facebook không né được giới hạn theo email
        }
        _clock.Now += TimeSpan.FromSeconds(61);
        Assert.Contains("quá nhiều lần", (await Assert.ThrowsAsync<BusinessException>(() => SendAsync("fb9"))).Message);
        _clock.Now += TimeSpan.FromHours(1);
        await SendAsync("fb9");
    }

    [Fact]
    public async Task OneFacebook_CannotSprayManyMailboxes()
    {
        for (var i = 1; i <= AccountRecoveryService.MaxCodesPerHour; i++) await SendAsync("spam", $"nan-nhan{i}@ichie.test");
        Assert.Contains("quá nhiều lần", (await Assert.ThrowsAsync<BusinessException>(() => SendAsync("spam", "nan-nhan9@ichie.test"))).Message);
        Assert.Equal(AccountRecoveryService.MaxCodesPerHour, _mail.Sent.Count);
    }

    [Fact]
    public async Task WrongCodes_KillTheCode_ThenLockTheEmailForTheDay()
    {
        var code = await SendAsync();
        for (var i = 0; i < AccountRecoveryService.MaxAttempts; i++) VerifyError(Wrong(code));
        Assert.Contains("không đúng", VerifyError(code));   // mã đúng cũng đã bị hủy

        _clock.Now += TimeSpan.FromMinutes(2);
        code = await SendAsync("fb2");
        for (var i = 0; i < AccountRecoveryService.MaxFailedPerDay - AccountRecoveryService.MaxAttempts; i++) VerifyError(Wrong(code), "fb2");
        Assert.Contains("quá nhiều lần", VerifyError(code, "fb2"));
        _clock.Now += TimeSpan.FromMinutes(2);
        await Assert.ThrowsAsync<BusinessException>(() => SendAsync("fb3"));
        _clock.Now += AccountRecoveryService.FailureWindow;
        await SendAsync("fb3");
    }

    [Fact]
    public async Task MailFailure_IsReported_AndCanRetryAtOnce()
    {
        _mail.Fail = true;
        Assert.Contains("Chưa gửi được mã", (await Assert.ThrowsAsync<BusinessException>(() => SendAsync())).Message);
        _mail.Fail = false;
        _otp.Verify("Facebook", "fb1", Mail, await SendAsync());
    }
}
