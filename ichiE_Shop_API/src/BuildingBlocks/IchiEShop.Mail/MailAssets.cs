namespace IchiEShop.Mail;

/// <summary>Ảnh dùng chung gắn sẵn trong thư viện (logo 144px, ~9KB — thu nhỏ từ wwwroot/assets/images/logo/ichie-logo.jpg).</summary>
public static class MailAssets
{
    private static readonly Lazy<InlineImage> LogoImage = new(() =>
    {
        using var stream = typeof(MailAssets).Assembly.GetManifestResourceStream("IchiEShop.Mail.Assets.logo-email.jpg")
            ?? throw new InvalidOperationException("Thiếu tài nguyên logo-email.jpg trong IchiEShop.Mail.");
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return new InlineImage(MailLayout.LogoCid, ms.ToArray(), "image/jpeg");
    });

    public static InlineImage Logo => LogoImage.Value;
}
