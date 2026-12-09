namespace IchiEShop.Mail;

/// <summary>
/// Một thư hoàn chỉnh: HTML, bản chữ thường (cho ứng dụng thư không hiện HTML — có bản này thư cũng ít bị coi là
/// thư rác hơn) và ảnh gắn trong thư (logo, ảnh sản phẩm) mà HTML tham chiếu bằng <c>src="cid:…"</c>.
/// </summary>
public sealed class MailContent
{
    public required string To { get; init; }
    public required string Subject { get; init; }
    public required string Html { get; init; }

    /// <summary>Bản chữ thường. Để trống thì tự rút từ <see cref="Html"/> (xem <see cref="MailText.FromHtml"/>).</summary>
    public string? Text { get; init; }

    public IReadOnlyList<InlineImage> Images { get; init; } = Array.Empty<InlineImage>();

    /// <summary>
    /// Header thêm vào thư, vd <c>List-Unsubscribe</c> + <c>List-Unsubscribe-Post</c> cho thư quảng cáo — Gmail hiện nút
    /// "Hủy đăng ký" cạnh tên người gửi (RFC 2369 / RFC 8058).
    /// </summary>
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();
}

/// <summary>Ảnh gắn trong thư. HTML dùng nó bằng <c>&lt;img src="cid:{ContentId}"&gt;</c>.</summary>
public sealed record InlineImage(string ContentId, byte[] Data, string MediaType);
