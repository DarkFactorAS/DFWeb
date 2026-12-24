using System.Diagnostics;
using AccountCommon.SharedModel;
using DarkFactorCoreNet.Pages;
using DFWeb.BE.Models;
using DFWeb.BE.Provider;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Xunit;

namespace DFWeb.FR.Tests;

public class PublicPageModelTests
{
    private static (FakePageProvider page, FakeMenuProvider menu, FakeLoginProvider login, FakeImageProvider image) Deps()
        => (new FakePageProvider(), new FakeMenuProvider(), new FakeLoginProvider(), new FakeImageProvider());

    [Fact]
    public void About_OnGet_SetsMessage()
    {
        var model = new AboutModel();
        model.OnGet();
        Assert.Equal("Your application description page.", model.Message);
    }

    [Fact]
    public void Error_OnGet_UsesActivityId_WhenActivityPresent()
    {
        var model = new ErrorModel { PageContext = new PageContext { HttpContext = new DefaultHttpContext() } };
        model.HttpContext.TraceIdentifier = "trace";
        using var activity = new Activity("test").Start();
        model.OnGet();
        Assert.Equal(activity.Id, model.RequestId);
        Assert.True(model.ShowRequestId);
    }

    [Fact]
    public void Error_OnGet_UsesTraceIdentifier_WhenNoActivity()
    {
        var previous = Activity.Current;
        Activity.Current = null;
        try
        {
            var model = new ErrorModel { PageContext = new PageContext { HttpContext = new DefaultHttpContext() } };
            model.HttpContext.TraceIdentifier = "trace-1";
            model.OnGet();
            Assert.Equal("trace-1", model.RequestId);
            Assert.True(model.ShowRequestId);
        }
        finally
        {
            Activity.Current = previous;
        }
    }

    [Fact]
    public void Error_ShowRequestId_FalseWhenEmpty()
    {
        var model = new ErrorModel();
        Assert.False(model.ShowRequestId);
        model.RequestId = "";
        Assert.False(model.ShowRequestId);
    }

    [Fact]
    public void Index_OnGet_UsesMainPageIdAndNewArticles()
    {
        var (page, menu, login, image) = Deps();
        page.MainPageId = 42;
        page.Articles = new List<TeaserPageContentModel> { new() { PageId = 1 }, new() { PageId = 2 } };
        var model = new IndexModel(page, menu, login, image);

        model.OnGet(999);

        Assert.Equal(42, page.LastGetPageId);
        Assert.Equal(10, page.LastNewArticleLimit);
        Assert.Equal(2, model.mainPageItems.Count);
        Assert.Equal("/Editor/EditMainPage", model.EditUrl);
    }

    [Fact]
    public void MainPage_OnGet_LoadsChildPages()
    {
        var (page, menu, login, image) = Deps();
        page.Children = new List<TeaserPageContentModel> { new() { PageId = 5 } };
        var model = new MainPage(page, menu, login, image);

        model.OnGet(7);

        Assert.Equal(7, page.LastParentId);
        Assert.Single(model.mainPageItems);
        Assert.Equal("/Editor/EditMainPage", model.EditUrl);
        Assert.Equal(7, model.PageId);
    }

    [Fact]
    public void MainPage_OnGet_ZeroId_UsesDefaultMenuId()
    {
        var (page, menu, login, image) = Deps();
        menu.DefaultId = 3;
        var model = new MainPage(page, menu, login, image);

        model.OnGet(0);

        Assert.Equal(3, page.LastGetPageId);
        Assert.Equal(3, page.LastParentId);
    }

    [Fact]
    public void Page_OnGet_LoadsArticleSections()
    {
        var (page, menu, login, image) = Deps();
        page.Sections = new List<ArticleSectionModel> { new(), new() };
        var model = new DarkFactorCoreNet.Pages.Page(page, menu, login, image);

        model.OnGet(9);

        Assert.Equal(2, model.articleSections.Count);
        Assert.Equal(9, page.LastSectionPageId);
        Assert.Equal("/Editor/EditPage", model.EditUrl);
        Assert.Equal("Title", model.Title);
    }

    [Fact]
    public void Page_OnGet_MissingPage_LeavesPageIdZero()
    {
        var (page, menu, login, image) = Deps();
        page.MainPage = null;
        var model = new DarkFactorCoreNet.Pages.Page(page, menu, login, image);

        model.OnGet(9);

        Assert.Equal(0, model.PageId);
        Assert.Null(model.Title);
    }

    [Fact]
    public void Login_OnGet_UsesGivenId()
    {
        var (page, menu, login, image) = Deps();
        var model = new LoginModel(login, page, menu, image);

        model.OnGet(5);

        Assert.Equal(5, menu.LastSelectedId);
        Assert.Equal(5, model.PageId);
        Assert.Equal("/Editor/EditMainPage", model.EditUrl);
    }

    [Fact]
    public void Login_OnGet_ZeroId_UsesDefault()
    {
        var (page, menu, login, image) = Deps();
        menu.DefaultId = 8;
        var model = new LoginModel(login, page, menu, image);

        model.OnGet(0);

        Assert.Equal(8, model.PageId);
    }

    [Theory]
    [InlineData(null, "pw")]
    [InlineData("", "pw")]
    [InlineData("  ", "pw")]
    [InlineData("user", null)]
    [InlineData("user", "")]
    [InlineData("user", " ")]
    public void Login_OnPost_MissingCredentials_RedirectsToFailed(string? user, string? pw)
    {
        var (page, menu, login, image) = Deps();
        var model = new LoginModel(login, page, menu, image);

        var result = model.OnPostAsync(user!, pw!);

        Assert.Equal("/Login/LoginFailed", Assert.IsType<RedirectResult>(result).Url);
        Assert.Equal(0, login.LoginCalls);
    }

    [Fact]
    public void Login_OnPost_Success_RedirectsToRoot()
    {
        var (page, menu, login, image) = Deps();
        var model = new LoginModel(login, page, menu, image);

        var result = model.OnPostAsync("user", "pw");

        Assert.Equal("/", Assert.IsType<RedirectResult>(result).Url);
        Assert.Equal(1, login.LoginCalls);
    }

    [Theory]
    [InlineData(AccountData.ErrorCode.WrongPassword)]
    [InlineData(AccountData.ErrorCode.UserDoesNotExist)]
    public void Login_OnPost_OtherErrorCodes_RedirectToFailed(AccountData.ErrorCode code)
    {
        var (page, menu, login, image) = Deps();
        login.Result = code;
        var model = new LoginModel(login, page, menu, image);

        var result = model.OnPostAsync("user", "pw");

        Assert.Equal("/Login/LoginFailed", Assert.IsType<RedirectResult>(result).Url);
    }

    private sealed class FakePageProvider : IPageProvider
    {
        public int MainPageId { get; set; } = 1;
        public int LastGetPageId { get; private set; }
        public int LastParentId { get; private set; }
        public int LastSectionPageId { get; private set; }
        public int LastNewArticleLimit { get; private set; }
        public PageContentModel? MainPage { get; set; } = new PageContentModel { ContentTitle = "Title", RelatedTags = "a b" };
        public List<TeaserPageContentModel> Articles { get; set; } = new();
        public List<TeaserPageContentModel> Children { get; set; } = new();
        public IList<ArticleSectionModel> Sections { get; set; } = new List<ArticleSectionModel>();

        public int GetMainPageId() => MainPageId;
        public PageContentModel GetPage(int pageId) { LastGetPageId = pageId; return MainPage!; }
        public List<TeaserPageContentModel> GetPagesWithParentId(int parentId) { LastParentId = parentId; return Children; }
        public List<TeaserPageContentModel> GetPagesWithTag(string tag)
            => tag == "a" ? new List<TeaserPageContentModel> { new() { PageId = 77 } } : new List<TeaserPageContentModel>();
        public List<TeaserPageContentModel> GetNewArticles(int maxArticles) { LastNewArticleLimit = maxArticles; return Articles; }
        public List<string> GetRelatedTags(int pageId) => new();
        public IList<ArticleSectionModel> GetArticleSections(int pageId) { LastSectionPageId = pageId; return Sections; }
    }

    private sealed class FakeMenuProvider : IMenuProvider
    {
        public int DefaultId { get; set; } = 1;
        public int LastSelectedId { get; private set; }
        public int GetDefaultId() => DefaultId;
        public List<MenuItem> GetTree(int pageId) => new();
        public List<MenuItem> SelectItem(int selectedItemId) { LastSelectedId = selectedItemId; return new(); }
    }

    private sealed class FakeLoginProvider : ILoginProvider
    {
        public int LoginCalls { get; private set; }
        public AccountData.ErrorCode Result { get; set; } = AccountData.ErrorCode.OK;
        public UserInfoModel GetLoginInfo() => new() { IsLoggedIn = false, UserAccessLevel = 0, Handle = string.Empty };
        public AccountData.ErrorCode LoginUser(string username, string password) { LoginCalls++; return Result; }
        public void Logout() { }
        public ReturnData ResetPasswordWithEmail(string email) => new();
        public ReturnData ResetPasswordWithCode(string code) => new();
        public ReturnData ResetPasswordWithToken(string password) => new();
    }

    private sealed class FakeImageProvider : IImageProvider
    {
        public Task<uint> UploadImage(int pageId, List<IFormFile> files) => Task.FromResult(0u);
        public Task<bool> UpdateImageData(int imageId, List<IFormFile> files) => Task.FromResult(false);
        public bool DeleteImage(int imageId) => false;
        public ImageModel GetImage(int imageId) => new();
        public byte[] GetRawImage(int imageId) => Array.Empty<byte>();
        public IList<ImageModel> GetImages(int imagesPrPage, int pageNumber) => new List<ImageModel>();
        public bool UpdateImage(int imageId, string filename) => false;
    }
}
