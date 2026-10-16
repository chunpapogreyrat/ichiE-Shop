using System.Text;
using System.Text.RegularExpressions;

namespace IchiEShop.Application.Common;

/// <summary>
/// Chuyển nội dung trang tĩnh (văn bản thuần admin soạn) thành HTML an toàn. Quy ước — đủ cho trang chính sách,
/// không cần trình soạn thảo:
/// <list type="bullet">
/// <item>Dòng trống ngăn cách các đoạn; xuống dòng trong đoạn giữ nguyên.</item>
/// <item><c>## Tiêu đề mục</c> → tiêu đề mục (cũng dùng làm mục lục).</item>
/// <item>Các dòng bắt đầu bằng <c>- </c> → danh sách gạch đầu dòng.</item>
/// <item><c>**chữ đậm**</c> → in đậm.</item>
/// </list>
/// Mọi chữ đều được mã hóa HTML TRƯỚC khi áp quy ước nên thẻ <c>&lt;script&gt;</c> hay thuộc tính lạ chỉ hiện như chữ.
/// </summary>
public static partial class PageContent
{
    public record Heading(string Id, string Text);

    [GeneratedRegex(@"\*\*(.+?)\*\*")]
    private static partial Regex BoldPattern();

    public static string ToHtml(string? content) => Render(content, out _);

    /// <summary>Các tiêu đề mục (<c>## …</c>) theo thứ tự, kèm id neo — để dựng mục lục.</summary>
    public static IReadOnlyList<Heading> Headings(string? content)
    {
        Render(content, out var headings);
        return headings;
    }

    private static string Render(string? content, out List<Heading> headings)
    {
        headings = new List<Heading>();
        if (string.IsNullOrWhiteSpace(content)) return string.Empty;

        var blocks = Regex.Split(content.Replace("\r\n", "\n").Trim(), @"\n\s*\n");
        var html = new StringBuilder();
        foreach (var raw in blocks)
        {
            var lines = raw.Split('\n').Select(l => l.TrimEnd()).Where(l => l.Length > 0).ToList();
            if (lines.Count == 0) continue;

            // Tiêu đề mục: dòng đầu "## ", các dòng còn lại (nếu có) thành đoạn ngay sau.
            if (lines[0].StartsWith("## "))
            {
                var text = lines[0][3..].Trim();
                var id = $"muc-{headings.Count + 1}";
                headings.Add(new Heading(id, text));
                html.Append("<h3 id=\"").Append(id).Append("\">").Append(Inline(text)).Append("</h3>\n");
                lines.RemoveAt(0);
                if (lines.Count == 0) continue;
            }

            if (lines.All(l => l.TrimStart().StartsWith("- ")))
            {
                html.Append("<ul>\n");
                foreach (var l in lines) html.Append("<li>").Append(Inline(l.TrimStart()[2..].Trim())).Append("</li>\n");
                html.Append("</ul>\n");
            }
            else
            {
                html.Append("<p>").Append(string.Join("<br>", lines.Select(l => Inline(l.Trim())))).Append("</p>\n");
            }
        }
        return html.ToString();
    }

    private static string Inline(string text) => BoldPattern().Replace(Encode(text), "<strong>$1</strong>");

    /// <summary>Chỉ mã hóa 5 ký tự có nghĩa trong HTML — giữ nguyên chữ tiếng Việt (WebUtility.HtmlEncode đổi "à" thành "&amp;#224;").</summary>
    private static string Encode(string text) => text
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");
}
