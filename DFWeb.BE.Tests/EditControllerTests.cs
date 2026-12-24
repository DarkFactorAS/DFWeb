using System.Net;
using DFWeb.BE.Api;
using DFWeb.BE.Models;
using DFWeb.BE.Provider;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DFWeb.BE.Tests;

public class EditControllerTests
{
    private static (EditController controller, FakeEditPageProvider edit, FakePageProvider page, FakeImageProvider image) Create()
    {
        var edit = new FakeEditPageProvider();
        var page = new FakePageProvider();
        var image = new FakeImageProvider();
        return (new EditController(edit, page, image), edit, page, image);
    }

    private static string Url(IActionResult result) => Assert.IsType<RedirectResult>(result).Url;

    [Theory]
    [InlineData(true, HttpStatusCode.OK)]
    [InlineData(false, HttpStatusCode.NotFound)]
    public void SaveMainPage_ReturnsStatus(bool ok, HttpStatusCode expected)
    {
        var (c, edit, _, _) = Create();
        edit.Result = ok;
        Assert.Equal(expected, c.SaveMainPage(new PageContentModel()).StatusCode);
    }

    [Theory]
    [InlineData(true, HttpStatusCode.OK)]
    [InlineData(false, HttpStatusCode.NotFound)]
    public void SavePage_ReturnsStatus(bool ok, HttpStatusCode expected)
    {
        var (c, edit, _, _) = Create();
        edit.Result = ok;
        Assert.Equal(expected, c.SavePage(new PageContentModel()).StatusCode);
    }

    [Fact]
    public void MoveDown_PageFound_MovesAndRedirectsToParent()
    {
        var (c, edit, page, _) = Create();
        page.Page = new PageContentModel { ParentId = 11 };
        Assert.Equal("/mainpage?id=11", Url(c.MoveDown(5)));
        Assert.True(edit.MovedDown);
    }

    [Fact]
    public void MoveDown_PageNull_RedirectsToPageId()
    {
        var (c, edit, _, _) = Create();
        Assert.Equal("/mainpage?id=5", Url(c.MoveDown(5)));
        Assert.False(edit.MovedDown);
    }

    [Fact]
    public void MoveUp_PageFound_MovesAndRedirectsToParent()
    {
        var (c, edit, page, _) = Create();
        page.Page = new PageContentModel { ParentId = 11 };
        Assert.Equal("/mainpage?id=11", Url(c.MoveUp(5)));
        Assert.True(edit.MovedUp);
    }

    [Fact]
    public void MoveUp_PageNull_RedirectsToPageId()
    {
        var (c, edit, _, _) = Create();
        Assert.Equal("/mainpage?id=5", Url(c.MoveUp(5)));
        Assert.False(edit.MovedUp);
    }

    [Theory]
    [InlineData(true, "/Editor/EditPage?id=5")]
    [InlineData(false, "/mainpage?id=5")]
    public void EditPage_RedirectsByPermission(bool can, string expected)
    {
        var (c, edit, _, _) = Create();
        edit.Result = can;
        Assert.Equal(expected, Url(c.EditPage(5)));
    }

    [Theory]
    [InlineData(true, "/")]
    [InlineData(false, "/page?id=5")]
    public void DeletePage_Redirects(bool ok, string expected)
    {
        var (c, edit, _, _) = Create();
        edit.Result = ok;
        Assert.Equal(expected, Url(c.DeletePage(5)));
    }

    [Fact]
    public void AddImage_NoSection_Success()
    {
        var (c, edit, _, _) = Create();
        Assert.Equal("/Editor/EditPage?id=5", Url(c.AddImage(5, 0, 9)));
        Assert.Equal(9u, edit.AddedImageId);
    }

    [Fact]
    public void AddImage_WithSection_Success()
    {
        var (c, edit, _, _) = Create();
        Assert.Equal("/Editor/EditPage?id=5", Url(c.AddImage(5, 3, 9)));
        Assert.Equal(3, edit.SectionId);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(3u)]
    public void AddImage_Failure_RedirectsWithError(uint sectionId)
    {
        var (c, edit, _, _) = Create();
        edit.Result = false;
        Assert.Equal("/Editor/EditPage?id=5&error=1", Url(c.AddImage(5, sectionId, 9)));
    }

    [Fact]
    public async Task UploadImage_Success()
    {
        var (c, _, _, image) = Create();
        image.UploadResult = 4;
        var result = await c.UploadImage(5, new List<IFormFile>());
        Assert.Equal("/Editor/EditPage?id=5", Url(result));
    }

    [Fact]
    public async Task UploadImage_ZeroImageId_RedirectsWithError()
    {
        var (c, _, _, image) = Create();
        image.UploadResult = 0;
        var result = await c.UploadImage(5, new List<IFormFile>());
        Assert.Equal("/Editor/EditPage?id=5&error=1", Url(result));
    }

    [Fact]
    public async Task UploadImage_AddImageFails_RedirectsWithError()
    {
        var (c, edit, _, image) = Create();
        image.UploadResult = 4;
        edit.Result = false;
        var result = await c.UploadImage(5, new List<IFormFile>());
        Assert.Equal("/Editor/EditPage?id=5&error=1", Url(result));
    }

    [Theory]
    [InlineData(true, "/Editor/EditPage?id=5")]
    [InlineData(false, "/Editor/EditPage?id=5&error=1")]
    public void UpdateArticleSection_Redirects(bool ok, string expected)
    {
        var (c, edit, _, _) = Create();
        edit.Result = ok;
        Assert.Equal(expected, Url(c.UpdateArticleSection(new ArticleSectionModel { PageId = 5 })));
    }

    [Theory]
    [InlineData(true, "OK")]
    [InlineData(false, "FAILED")]
    public void DeleteArticleSection_ReturnsStatusText(bool ok, string expected)
    {
        var (c, edit, _, _) = Create();
        edit.Result = ok;
        Assert.Equal(expected, c.DeleteArticleSection(new ArticleSectionModel()));
    }

    [Theory]
    [InlineData(true, "/Editor/EditPage?id=5")]
    [InlineData(false, "/Editor/EditPage?id=5&error=1")]
    public void ChangeSectionLayout_Redirects(bool ok, string expected)
    {
        var (c, edit, _, _) = Create();
        edit.Result = ok;
        Assert.Equal(expected, Url(c.ChangeSectionLayout(5, 2, 1)));
    }

    [Theory]
    [InlineData(true, "/Editor/EditPage?id=5")]
    [InlineData(false, "/Editor/EditPage?id=5&error=2")]
    public void ChangeAccess_Redirects(bool ok, string expected)
    {
        var (c, edit, _, _) = Create();
        edit.Result = ok;
        Assert.Equal(expected, Url(c.ChangeAccess(5, 1)));
    }

    private sealed class FakeEditPageProvider : IEditPageProvider
    {
        public bool Result { get; set; } = true;
        public bool MovedUp { get; private set; }
        public bool MovedDown { get; private set; }
        public uint AddedImageId { get; private set; }
        public int SectionId { get; private set; }

        public bool CreatePage(int pageId, string pageTitle) => Result;
        public bool SaveMainPage(PageContentModel mainPage) => Result;
        public bool CreateChildPage(int parentPageId, string pageTitle) => Result;
        public bool SaveFullPage(PageContentModel pageModel) => Result;
        public bool CreateArticleSection(int pageId, string title, string content) => Result;
        public bool UpdateArticleSection(ArticleSectionModel articleSectionModel) => Result;
        public bool DeleteArticleSection(ArticleSectionModel articleSectionModel) => Result;
        public bool ChangeSectionLayout(int articleId, int layout) => Result;
        public bool MovePageUp(TeaserPageContentModel page) { MovedUp = true; return Result; }
        public bool MovePageDown(TeaserPageContentModel page) { MovedDown = true; return Result; }
        public bool CanEditPage() => Result;
        public bool AddImage(int pageID, uint imageId) { AddedImageId = imageId; return Result; }
        public bool AddImageToSection(int sectionId, uint imageId) { SectionId = sectionId; return Result; }
        public bool DeletePage(int pageId) => Result;
        public bool ChangeAccess(int pageId, int accessLevel) => Result;
    }

    private sealed class FakePageProvider : IPageProvider
    {
        public PageContentModel? Page { get; set; }

        public int GetMainPageId() => 1;
        public PageContentModel GetPage(int pageId) => Page!;
        public List<TeaserPageContentModel> GetPagesWithParentId(int parentId) => new();
        public List<TeaserPageContentModel> GetPagesWithTag(string tag) => new();
        public List<TeaserPageContentModel> GetNewArticles(int maxArticles) => new();
        public List<string> GetRelatedTags(int pageId) => new();
        public IList<ArticleSectionModel> GetArticleSections(int pageId) => new List<ArticleSectionModel>();
    }

    private sealed class FakeImageProvider : IImageProvider
    {
        public uint UploadResult { get; set; }

        public Task<uint> UploadImage(int pageId, List<IFormFile> files) => Task.FromResult(UploadResult);
        public Task<bool> UpdateImageData(int imageId, List<IFormFile> files) => Task.FromResult(true);
        public bool DeleteImage(int imageId) => true;
        public ImageModel GetImage(int imageId) => new();
        public byte[] GetRawImage(int imageId) => Array.Empty<byte>();
        public IList<ImageModel> GetImages(int imagesPrPage, int pageNumber) => new List<ImageModel>();
        public bool UpdateImage(int imageId, string filename) => true;
    }
}
