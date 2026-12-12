using System.Collections.Concurrent;
using IchiEShop.Identity.Application.Interfaces;

namespace IchiEShop.Identity.Test.TestSupport;

/// <summary>"Máy chủ ảnh" Google/Facebook giả: địa chỉ → nội dung. Địa chỉ lạ → <c>null</c>; <see cref="Broken"/> → ném lỗi mạng.</summary>
public sealed class FakeAvatarDownloader : IExternalAvatarDownloader
{
    public const string Broken = "https://lh3.googleusercontent.com/broken";
    public ConcurrentDictionary<string, byte[]> Pictures { get; } = new();

    public Task<byte[]?> DownloadAsync(string url, int maxBytes, CancellationToken ct = default) =>
        url == Broken ? throw new HttpRequestException("mất mạng") : Task.FromResult(Pictures.GetValueOrDefault(url));
}

/// <summary>Giữ ảnh đại diện trong bộ nhớ — test không ghi file vào mã nguồn. Bản ghi file thật: <c>AvatarFilesTests</c>.</summary>
public sealed class FakeAvatarStore : IAvatarStore
{
    public ConcurrentDictionary<string, byte[]> Files { get; } = new();

    public Task<string> SaveAsync(byte[] image, string extension)
    {
        var url = $"http://localhost:5100/uploads/avatars/{Guid.NewGuid():N}{extension}";
        Files[url] = image;
        return Task.FromResult(url);
    }

    public void Delete(string? url) { if (url is not null) Files.TryRemove(url, out _); }
}
