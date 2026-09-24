using System.Globalization;
using System.Text;

namespace IchiEShop.Application.Common;

/// <summary>
/// Dựng file CSV cho nút "Xuất file" của khu admin.
/// <list type="bullet">
/// <item>UTF-8 có BOM + phân tách bằng dấu chấm phẩy → Excel (máy đặt vùng Việt Nam) hiện đúng tiếng Việt và đúng cột.</item>
/// <item>Chống CSV/formula injection: ô văn bản bắt đầu bằng <c>= + - @</c> (tên, nội dung liên hệ… do người dùng nhập) được thêm <c>'</c> phía trước để Excel không thực thi thành công thức. Số truyền vào kiểu số nên không bị ảnh hưởng.</item>
/// </list>
/// </summary>
public static class CsvBuilder
{
    public const char Delimiter = ';';

    public static byte[] Build(IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<object?>> rows)
    {
        var sb = new StringBuilder();
        sb.Append(string.Join(Delimiter, headers.Select(h => Cell(h, guard: false)))).Append("\r\n");
        foreach (var row in rows)
            sb.Append(string.Join(Delimiter, row.Select(v => Cell(v)))).Append("\r\n");

        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }

    public static string Cell(object? value, bool guard = true) => value switch
    {
        null => "",
        DateTime d => d.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
        DateOnly d => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        bool b => b ? "Có" : "Không",
        decimal m => m.ToString("0.##", CultureInfo.InvariantCulture),
        double m => m.ToString("0.##", CultureInfo.InvariantCulture),
        int or long or short => Convert.ToString(value, CultureInfo.InvariantCulture)!,
        _ => Escape(value.ToString() ?? "", guard)
    };

    private static string Escape(string text, bool guard)
    {
        if (guard && text.Length > 0 && "=+-@\t\r".Contains(text[0])) text = "'" + text;
        return text.IndexOfAny(new[] { Delimiter, '"', '\r', '\n' }) >= 0
            ? "\"" + text.Replace("\"", "\"\"") + "\""
            : text;
    }
}
