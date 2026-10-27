using IchiEShop.Catalog.Application.Interfaces;

namespace IchiEShop.Catalog.Test.TestSupport;

/// <summary>Thay <see cref="IFileStorage"/> trong test: không đụng đĩa thật, chỉ nhớ những gì đã lưu/xóa để test kiểm tra được.</summary>
public class FakeFileStorage : IFileStorage
{
    public record SavedFile(string Url, string ContentType, string Folder, int OwnerId, long Bytes);

    private readonly List<SavedFile> _saved = new();
    private readonly List<string> _deleted = new();
    private int _counter;

    public IReadOnlyList<SavedFile> Saved => _saved;
    public IReadOnlyList<string> Deleted => _deleted;

    /// <summary>Đặt true để lần lưu kế tiếp ném lỗi (giả lập đầy đĩa/mất quyền ghi) — kiểm luồng dọn dẹp khi lưu file thất bại.</summary>
    public bool FailNextSave { get; set; }

    public Task<string> SaveImageAsync(Stream content, string contentType, string folder, int ownerId)
    {
        if (FailNextSave) { FailNextSave = false; throw new IOException("Giả lập lỗi ghi file."); }
        var bytes = content.Length;
        var url = $"http://localhost:5100/uploads/{folder}/{ownerId}/fake-{++_counter}.jpg";
        _saved.Add(new SavedFile(url, contentType, folder, ownerId, bytes));
        return Task.FromResult(url);
    }

    public void Delete(string? imageUrl)
    {
        if (!string.IsNullOrWhiteSpace(imageUrl)) _deleted.Add(imageUrl);
    }
}
