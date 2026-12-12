using System.Net;
using IchiEShop.Identity.Infrastructure.Avatars;
using IchiEShop.Identity.Infrastructure.Security;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;

namespace IchiEShop.Identity.Test.Services;

/// <summary>Tải ảnh Google/Facebook (chỉ tên miền của họ, có giới hạn) và cất file ảnh đại diện trên đĩa.</summary>
public class AvatarFilesTests
{
    private sealed class FakeWeb(Func<Uri, HttpResponseMessage> reply) : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request.RequestUri!);
            return Task.FromResult(reply(request.RequestUri!));
        }
    }

    private static HttpResponseMessage Image(int bytes) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[bytes]) };

    private static HttpResponseMessage RedirectTo(string url)
    {
        var resp = new HttpResponseMessage(HttpStatusCode.Found);
        resp.Headers.Location = new Uri(url);
        return resp;
    }

    [Theory]
    [InlineData("https://lh3.googleusercontent.com/a/x=s256-c", true)]
    [InlineData("https://scontent.fsgn2-1.fna.fbcdn.net/v/a.jpg?oh=1", true)]
    [InlineData("https://platform-lookaside.fbsbx.com/platform/profilepic/?asid=1", true)]
    [InlineData("http://lh3.googleusercontent.com/a", false)]            // không HTTPS
    [InlineData("https://lh3.googleusercontent.com:8443/a", false)]
    [InlineData("https://googleusercontent.com.evil.example/a", false)]
    [InlineData("https://evilfbcdn.net/a", false)]
    [InlineData("https://localhost/a", false)]
    [InlineData("https://169.254.169.254/metadata", false)]
    public async Task Download_OnlyFromGoogleAndFacebookHosts(string url, bool allowed)
    {
        var web = new FakeWeb(_ => Image(10));
        var image = await new ExternalAvatarDownloader(new HttpClient(web)).DownloadAsync(url, 100);
        Assert.Equal(allowed, image is not null);
        Assert.Equal(allowed ? 1 : 0, web.Requests.Count);
    }

    [Fact]
    public async Task Download_RedirectToOtherHost_IsNotFollowed()
    {
        var web = new FakeWeb(_ => RedirectTo("https://identity/internal"));
        Assert.Null(await new ExternalAvatarDownloader(new HttpClient(web)).DownloadAsync("https://lh3.googleusercontent.com/a", 100));
        Assert.Single(web.Requests);
    }

    [Fact]
    public async Task Download_FollowsRedirectWithinFacebook_AndRejectsTooLarge()
    {
        var web = new FakeWeb(u => u.Host.EndsWith("fbsbx.com") ? RedirectTo("https://scontent.xx.fbcdn.net/a.jpg") : Image(101));
        var downloader = new ExternalAvatarDownloader(new HttpClient(web));
        Assert.Equal(101, (await downloader.DownloadAsync("https://platform-lookaside.fbsbx.com/p", 101))!.Length);
        Assert.Null(await downloader.DownloadAsync("https://platform-lookaside.fbsbx.com/p", 100));
    }

    [Theory]
    [InlineData("https://lh3.googleusercontent.com/a/ABC=s96-c", "https://lh3.googleusercontent.com/a/ABC=s256-c")]
    [InlineData("https://lh3.googleusercontent.com/a/ABC", "https://lh3.googleusercontent.com/a/ABC")]
    [InlineData(null, null)]
    public void GooglePicture_IsRequestedLarger(string? given, string? expected) =>
        Assert.Equal(expected, GoogleTokenValidator.LargerPicture(given));

    [Fact]
    public async Task Store_SavesAndDeletes_OnlyInsideAvatarFolder()
    {
        var root = Directory.CreateTempSubdirectory("ichie-avatar-").FullName;
        try
        {
            var env = new Env(root);
            var store = new LocalAvatarStore(env, new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["App:SelfUrl"] = "https://shop.example/" }).Build());

            var url = await store.SaveAsync(new byte[] { 1, 2, 3 }, ".jpg");
            Assert.StartsWith("https://shop.example/uploads/avatars/", url);
            Assert.Single(Directory.GetFiles(LocalAvatarStore.DirectoryOf(env)));

            var outside = Path.Combine(root, "wwwroot", "uploads", "giu-lai.txt");
            await File.WriteAllTextAsync(outside, "x");
            store.Delete("https://shop.example/uploads/avatars/../giu-lai.txt");
            store.Delete("https://lh3.googleusercontent.com/a.jpg");
            store.Delete("");
            store.Delete(null);
            Assert.True(File.Exists(outside));

            store.Delete(url);
            Assert.Empty(Directory.GetFiles(LocalAvatarStore.DirectoryOf(env)));
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    private sealed class Env(string root) : IWebHostEnvironment
    {
        public string ContentRootPath { get; set; } = root;
        public string WebRootPath { get; set; } = "";
        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Test";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
