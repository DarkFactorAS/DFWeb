using AccountCommon.SharedModel;
using DarkFactorCoreNet.Editor;
using DarkFactorCoreNet.Pages;
using DFWeb.BE.Models;
using DFWeb.BE.Provider;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DFWeb.FR.Tests;

public class EditorPageModelTests
{
    // ---- EditModel ----

    [Fact]
    public void EditModel_OnGet_PageFound_SetsEditFlags()
    {
        var pageProvider = new FakePageProvider { Page = new PageContentModel { ContentTitle = "T", RelatedTags = "a" } };
        var model = new EditModel(new FakeEditPageProvider(), new FakeImageProvider(), pageProvider, new FakeMenuProvider(), new FakeLoginProvider());

        model.OnGet(5);

        Assert.True(model.IsEdit);
        Assert.True(model.pageModel.IsEdit);
        Assert.Equal(5, model.PageId);
        Assert.Equal("/Editor/EditPage", model.EditUrl);
    }

    [Fact]
    public void EditModel_OnGet_PageNull_StillSetsIsEdit()
    {
        var model = new EditModel(new FakeEditPageProvider(), new FakeImageProvider(), new FakePageProvider { Page = null }, new FakeMenuProvider(), new FakeLoginProvider());

        model.OnGet(5);

        Assert.True(model.IsEdit);
        Assert.Null(model.pageModel);
    }

    [Fact]
    public void EditModel_OnPostCreateArticleSection_CreatesAndRedirects()
    {
        var edit = new FakeEditPageProvider();
        var model = new EditModel(edit, new FakeImageProvider(), new FakePageProvider(), new FakeMenuProvider(), new FakeLoginProvider());

        var result = model.OnPostCreateArticleSection(7);

        Assert.Equal("/Editor/EditPage?id=7", Assert.IsType<RedirectResult>(result).Url);
        Assert.Equal(7, edit.CreatedSectionPageId);
    }

    [Fact]
    public void EditModel_OnPostUpdateArticleSection_CreatesAndRedirects()
    {
        var edit = new FakeEditPageProvider();
        var model = new EditModel(edit, new FakeImageProvider(), new FakePageProvider(), new FakeMenuProvider(), new FakeLoginProvider());

        var result = model.OnPostUpdateArticleSection(8);

        Assert.Equal("/Editor/EditPage?pageId=8", Assert.IsType<RedirectResult>(result).Url);
        Assert.Equal(8, edit.CreatedSectionPageId);
    }

    // ---- EditImageModel ----

    [Fact]
    public void EditImageModel_OnGet_LoadsImage()
    {
        var images = new FakeImageProvider { Image = new ImageModel() };
        var model = new EditImageModel(new FakeMenuProvider(), images, new FakeLoginProvider());

        model.OnGet(3, 9);

        Assert.Equal(3, model.pageId);
        Assert.Equal(9, model.imageId);
        Assert.Same(images.Image, model.imageModel);
        Assert.Equal(9, images.LastGetImageId);
    }

    [Fact]
    public void EditImageModel_OnGet_ImageNull()
    {
        var model = new EditImageModel(new FakeMenuProvider(), new FakeImageProvider { Image = null }, new FakeLoginProvider());

        model.OnGet(3, 9);

        Assert.Null(model.imageModel);
    }

    [Fact]
    public void EditImageModel_OnPostAsync_UpdatesImageAndRedirects()
    {
        var images = new FakeImageProvider();
        var model = new EditImageModel(new FakeMenuProvider(), images, new FakeLoginProvider());

        var result = model.OnPostAsync(3, 9, "pic.png");

        Assert.Equal("/Editor/ImageSelector?pageId=3", Assert.IsType<RedirectResult>(result).Url);
        Assert.Equal((9, "pic.png"), images.LastUpdate);
    }

    // ---- ImageSelectorModel ----

    [Fact]
    public void ImageSelectorModel_Constructor_InitializesEmptyList()
    {
        var model = new ImageSelectorModel(new FakeImageProvider());

        Assert.Empty(model.imageList);
    }

    [Fact]
    public void ImageSelectorModel_OnGet_DefaultsAndPaging()
    {
        var images = new FakeImageProvider { Images = new List<ImageModel> { new(), new() } };
        var model = new ImageSelectorModel(images);

        model.OnGet(4);

        Assert.Equal(4, model.pageId);
        Assert.Equal(0, model.sectionId);
        Assert.Equal(0, model.prevImagePageId);
        Assert.Equal(1, model.nextImagePageId);
        Assert.Equal((9, 0), images.LastGetImages);
        Assert.Equal(2, model.imageList.Count);
    }

    [Fact]
    public void ImageSelectorModel_OnGet_WithPaging()
    {
        var images = new FakeImageProvider();
        var model = new ImageSelectorModel(images);

        model.OnGet(4, 6, 3);

        Assert.Equal(6, model.sectionId);
        Assert.Equal(2, model.prevImagePageId);
        Assert.Equal(4, model.nextImagePageId);
        Assert.Equal((9, 3), images.LastGetImages);
    }

    [Fact]
    public void ImageSelectorModel_OnGet_NullImageList()
    {
        var model = new ImageSelectorModel(new FakeImageProvider { Images = null });

        model.OnGet(4);

        Assert.Null(model.imageList);
    }

    // ---- EditMainPage ----

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    public void EditMainPage_OnGet_ShowEditorDependsOnAccessLevel(int level, bool expected)
    {
        var model = CreateEditMainPage(new FakeLoginProvider { Info = new UserInfoModel { IsLoggedIn = true, UserAccessLevel = level } });

        model.OnGet(1);

        Assert.Equal(expected, model.ShowEditor);
        Assert.Equal("/Editor/EditMainPage", model.EditUrl);
    }

    [Fact]
    public void EditMainPage_OnGet_NoUserInfo_ShowEditorFalse()
    {
        var model = CreateEditMainPage(new FakeLoginProvider { Info = null });

        model.OnGet(1);

        Assert.False(model.ShowEditor);
    }

    private static EditMainPage CreateEditMainPage(FakeLoginProvider login) =>
        new(new FakeEditPageProvider(), new FakePageProvider(), new FakeMenuProvider(), login, new FakeImageProvider());

    // ---- DeleteModel ----

    [Fact]
    public void DeleteModel_OnGet_SetsTitle()
    {
        var model = new DeleteModel(new FakePageProvider(), new FakeMenuProvider(), new FakeLoginProvider(), new FakeImageProvider());

        model.OnGet(2);

        Assert.Equal("Delete page", model.Title);
    }

    // ---- Fakes ----

    private sealed class FakePageProvider : IPageProvider
    {
        public PageContentModel? Page { get; set; } = new PageContentModel { ContentTitle = "Title", RelatedTags = "" };

        public int GetMainPageId() => 1;
        public PageContentModel GetPage(int pageId) => Page!;
        public List<TeaserPageContentModel> GetPagesWithParentId(int parentId) => new();
        public List<TeaserPageContentModel> GetPagesWithTag(string tag) => new();
        public List<TeaserPageContentModel> GetNewArticles(int maxArticles) => new();
        public List<string> GetRelatedTags(int pageId) => new();
        public IList<ArticleSectionModel> GetArticleSections(int pageId) => new List<ArticleSectionModel>();
    }

    private sealed class FakeMenuProvider : IMenuProvider
    {
        public int GetDefaultId() => 1;
        public List<MenuItem> GetTree(int pageId) => new();
        public List<MenuItem> SelectItem(int selectedItemId) => new();
    }

    private sealed class FakeLoginProvider : ILoginProvider
    {
        public UserInfoModel? Info { get; set; } = new UserInfoModel { IsLoggedIn = false, UserAccessLevel = 0, Handle = "" };

        public UserInfoModel GetLoginInfo() => Info!;
        public AccountData.ErrorCode LoginUser(string username, string password) => AccountData.ErrorCode.OK;
        public void Logout() { }
        public ReturnData ResetPasswordWithEmail(string email) => new();
        public ReturnData ResetPasswordWithCode(string code) => new();
        public ReturnData ResetPasswordWithToken(string password) => new();
    }

    private sealed class FakeImageProvider : IImageProvider
    {
        public ImageModel? Image { get; set; } = new ImageModel();
        public IList<ImageModel>? Images { get; set; } = new List<ImageModel>();
        public int LastGetImageId { get; private set; }
        public (int, string)? LastUpdate { get; private set; }
        public (int, int)? LastGetImages { get; private set; }

        public Task<uint> UploadImage(int pageId, List<IFormFile> files) => Task.FromResult(0u);
        public Task<bool> UpdateImageData(int imageId, List<IFormFile> files) => Task.FromResult(false);
        public bool DeleteImage(int imageId) => false;

        public ImageModel GetImage(int imageId)
        {
            LastGetImageId = imageId;
            return Image!;
        }

        public byte[] GetRawImage(int imageId) => Array.Empty<byte>();

        public IList<ImageModel> GetImages(int imagesPrPage, int pageNumber)
        {
            LastGetImages = (imagesPrPage, pageNumber);
            return Images!;
        }

        public bool UpdateImage(int imageId, string filename)
        {
            LastUpdate = (imageId, filename);
            return true;
        }
    }

    private sealed class FakeEditPageProvider : IEditPageProvider
    {
        public int CreatedSectionPageId { get; private set; }

        public bool CreatePage(int pageId, string pageTitle) => true;
        public bool SaveMainPage(PageContentModel mainPage) => true;
        public bool CreateChildPage(int parentPageId, string pageTitle) => true;
        public bool SaveFullPage(PageContentModel pageModel) => true;

        public bool CreateArticleSection(int pageId, string title, string content)
        {
            CreatedSectionPageId = pageId;
            return true;
        }

        public bool UpdateArticleSection(ArticleSectionModel articleSectionModel) => true;
        public bool DeleteArticleSection(ArticleSectionModel articleSectionModel) => true;
        public bool ChangeSectionLayout(int articleId, int layout) => true;
        public bool MovePageUp(TeaserPageContentModel page) => true;
        public bool MovePageDown(TeaserPageContentModel page) => true;
        public bool CanEditPage() => true;
        public bool AddImage(int pageID, uint imageId) => true;
        public bool AddImageToSection(int sectionId, uint imageId) => true;
        public bool DeletePage(int pageId) => true;
        public bool ChangeAccess(int pageId, int accessLevel) => true;
    }
}
