using DFWeb.BE.Models;
using DFWeb.BE.Provider;
using DFWeb.BE.Repository;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace DFWeb.BE.Tests;

public class ImageProviderTests
{
    private static IFormFile File(string name, byte[] data)
    {
        return new FormFile(new MemoryStream(data), 0, data.Length, "file", name);
    }

    private static (ImageProvider provider, FakeImageRepository repo) Create(bool canEdit = true)
    {
        var repo = new FakeImageRepository();
        return (new ImageProvider(new FakeUserSessionProvider { CanEdit = canEdit }, repo), repo);
    }

    [Fact]
    public async Task UploadImage_CannotEdit_ReturnsZero()
    {
        var (p, repo) = Create(false);

        Assert.Equal(0u, await p.UploadImage(1, new List<IFormFile> { File("a.png", new byte[] { 1 }) }));
        Assert.Null(repo.UploadedName);
    }

    [Fact]
    public async Task UploadImage_EmptyListOrEmptyFile_ReturnsZero()
    {
        var (p, repo) = Create();

        Assert.Equal(0u, await p.UploadImage(1, new List<IFormFile>()));
        Assert.Equal(0u, await p.UploadImage(1, new List<IFormFile> { File("a.png", Array.Empty<byte>()) }));
        Assert.Null(repo.UploadedName);
    }

    [Fact]
    public async Task UploadImage_UsesFirstNonEmptyFile()
    {
        var (p, repo) = Create();
        var files = new List<IFormFile> { File("empty.png", Array.Empty<byte>()), File("a.png", new byte[] { 1, 2, 3 }), File("b.png", new byte[] { 9 }) };

        var id = await p.UploadImage(4, files);

        Assert.Equal(77u, id);
        Assert.Equal(4, repo.UploadedPageId);
        Assert.Equal("a.png", repo.UploadedName);
        Assert.Equal(new byte[] { 1, 2, 3 }, repo.UploadedData);
    }

    [Fact]
    public async Task UpdateImageData_CannotEdit_ReturnsFalse()
    {
        var (p, repo) = Create(false);

        Assert.False(await p.UpdateImageData(1, new List<IFormFile> { File("a.png", new byte[] { 1 }) }));
        Assert.Null(repo.UpdatedName);
    }

    [Fact]
    public async Task UpdateImageData_EmptyListOrEmptyFile_ReturnsFalse()
    {
        var (p, repo) = Create();

        Assert.False(await p.UpdateImageData(1, new List<IFormFile>()));
        Assert.False(await p.UpdateImageData(1, new List<IFormFile> { File("a.png", Array.Empty<byte>()) }));
        Assert.Null(repo.UpdatedName);
    }

    [Fact]
    public async Task UpdateImageData_UsesFirstNonEmptyFile()
    {
        var (p, repo) = Create();

        var ok = await p.UpdateImageData(5, new List<IFormFile> { File("a.png", new byte[] { 4, 5 }) });

        Assert.True(ok);
        Assert.Equal(5, repo.UpdatedId);
        Assert.Equal("a.png", repo.UpdatedName);
        Assert.Equal(new byte[] { 4, 5 }, repo.UpdatedData);
    }

    [Fact]
    public void DeleteImage_RespectsEditPermission()
    {
        var (denied, deniedRepo) = Create(false);
        Assert.False(denied.DeleteImage(1));
        Assert.Equal(0, deniedRepo.DeleteCalls);

        var (allowed, repo) = Create();
        Assert.True(allowed.DeleteImage(1));
        Assert.Equal(1, repo.DeleteCalls);
    }

    [Fact]
    public void GetImage_GetRawImage_UpdateImage_Delegate()
    {
        var (p, repo) = Create(false);

        Assert.Same(repo.Image, p.GetImage(3));
        Assert.Same(repo.Raw, p.GetRawImage(3));
        Assert.True(p.UpdateImage(3, "x.png"));
        Assert.Equal("x.png", repo.RenamedTo);
    }

    [Fact]
    public void GetImages_CannotEdit_ReturnsNull()
    {
        var (p, _) = Create(false);

        Assert.Null(p.GetImages(10, 1));
    }

    [Fact]
    public void GetImages_CanEdit_ReturnsRepositoryList()
    {
        var (p, repo) = Create();

        Assert.Same(repo.Images, p.GetImages(10, 1));
    }

    private sealed class FakeImageRepository : IImageRepository
    {
        public ImageModel Image { get; } = new();
        public byte[] Raw { get; } = new byte[] { 1 };
        public List<ImageModel> Images { get; } = new();
        public int UploadedPageId;
        public string? UploadedName, UpdatedName, RenamedTo;
        public byte[]? UploadedData, UpdatedData;
        public int UpdatedId, DeleteCalls;

        public uint UploadImage(int pageId, string filename, byte[] data)
        {
            UploadedPageId = pageId; UploadedName = filename; UploadedData = data; return 77;
        }

        public bool DeleteImage(int imageId) { DeleteCalls++; return true; }
        public ImageModel GetImage(int imageId) => Image;
        public byte[] GetRawImage(int imageId) => Raw;
        public List<ImageModel> GetImages(int imagesPrPage, int pageNumber) => Images;
        public bool UpdateImage(int imageId, string filename) { RenamedTo = filename; return true; }

        public bool UpdateImageData(int imageId, string filename, byte[] data)
        {
            UpdatedId = imageId; UpdatedName = filename; UpdatedData = data; return true;
        }
    }

    private sealed class FakeUserSessionProvider : IUserSessionProvider
    {
        public bool CanEdit { get; set; }
        public void RemoveSession() { }
        public void SetUser(UserModel user) { }
        public UserModel GetUser() => new();
        public string GetUsername() => "";
        public string GetToken() => "";
        public bool IsLoggedIn() => CanEdit;
        public bool CanEditPage() => CanEdit;
    }
}
