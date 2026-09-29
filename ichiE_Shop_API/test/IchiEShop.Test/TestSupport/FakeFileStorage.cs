using IchiEShop.Application.Interfaces.Services;

namespace IchiEShop.Test.TestSupport;

/// <summary>Thay <see cref="IFileStorage"/> trong test: không đụng đĩa thật, chỉ nhớ những gì đã lưu/xóa để test kiểm tra được.</summary>
public class FakeFileStorage : IFileStorage
{
    public record SavedFile(string Url, string ContentType, string Folder, int OwnerId, long Bytes);

    private readonly List<SavedFile> _saved = new();
    private readonly List<string> _deleted = new();
    private int _counter;

    public IReadOnlyList<SavedFile> Saved => _saved;
    public IReadOnlyList<string> Deleted => _deleted;

    public Task<string> SaveImageAsync(Stream content, string contentType, string folder, int ownerId)
    {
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
