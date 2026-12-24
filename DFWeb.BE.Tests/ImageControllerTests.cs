using DFWeb.BE.Api;
using DFWeb.BE.Models;
using DFWeb.BE.Provider;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DFWeb.BE.Tests;

public class ImageControllerTests
{
    [Fact]
    public async Task UploadImage_ReturnsProviderValue()
    {
        var provider = new FakeImageProvider { UploadResult = 42 };
        var controller = new ImageController(provider);

        var result = await controller.UploadImage(7, new List<IFormFile>());

        Assert.Equal(42u, result);
        Assert.Equal(7, provider.UploadPageId);
    }

    [Fact]
    public void DeleteImage_RedirectsAndCallsProvider()
    {
        var provider = new FakeImageProvider();
        var controller = new ImageController(provider);

        var result = controller.DeleteImage(3, 9);

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/Editor/ImageSelector?pageId=3", redirect.Url);
        Assert.Equal(9, provider.DeletedImageId);
    }

    [Fact]
    public void GetImage_WithBytes_ReturnsPngFile()
    {
        var bytes = new byte[] { 1, 2, 3 };
        var provider = new FakeImageProvider { RawImage = bytes };
        var controller = new ImageController(provider);

        var result = controller.GetImage(5);

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("image/png", file.ContentType);
        Assert.Equal(bytes, file.FileContents);
    }

    [Fact]
    public void GetImage_WithoutBytes_ReturnsNull()
    {
        var controller = new ImageController(new FakeImageProvider { RawImage = null });

        Assert.Null(controller.GetImage(5));
    }

    [Fact]
    public async Task UploadImageData_RedirectsToEditImage()
    {
        var provider = new FakeImageProvider();
        var controller = new ImageController(provider);

        var result = await controller.UploadImageData(4, 8, new List<IFormFile>());

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/Editor/EditImage?pageId=4&imageId=8", redirect.Url);
        Assert.Equal(8, provider.UpdatedImageId);
    }

    private sealed class FakeImageProvider : IImageProvider
    {
        public uint UploadResult { get; set; }
        public byte[]? RawImage { get; set; }
        public int UploadPageId { get; private set; }
        public int DeletedImageId { get; private set; }
        public int UpdatedImageId { get; private set; }

        public Task<uint> UploadImage(int pageId, List<IFormFile> files)
        {
            UploadPageId = pageId;
            return Task.FromResult(UploadResult);
        }

        public Task<bool> UpdateImageData(int imageId, List<IFormFile> files)
        {
            UpdatedImageId = imageId;
            return Task.FromResult(true);
        }

        public bool DeleteImage(int imageId)
        {
            DeletedImageId = imageId;
            return true;
        }

        public ImageModel GetImage(int imageId) => new();
        public byte[] GetRawImage(int imageId) => RawImage!;
        public IList<ImageModel> GetImages(int imagesPrPage, int pageNumber) => new List<ImageModel>();
        public bool UpdateImage(int imageId, string filename) => true;
    }
}
