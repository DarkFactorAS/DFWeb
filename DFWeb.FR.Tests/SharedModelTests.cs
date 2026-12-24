using AccountCommon.SharedModel;
using DFWeb.BE.Models;
using DFWeb.BE.Provider;
using DFWeb.FR.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Xunit;

namespace DFWeb.FR.Tests;

public class SharedModelTests
{
    private sealed class TestMenuPageModel : MenuPageModel
    {
        public TestMenuPageModel(IMenuProvider m, ILoginProvider l) : base(m, l) { }
        public void CallGetMenuData(int id) => GetMenuData(id);
    }

    [Fact]
    public void MenuPageModel_GetMenuData_SetsMenuTreeAndUser()
    {
        var menu = new FakeMenuProvider();
        var model = new TestMenuPageModel(menu, new FakeLoginProvider());

        model.CallGetMenuData(5);

        Assert.Equal(5, menu.LastSelectedId);
        Assert.Same(menu.Items, model.menuItems);
        Assert.Same(menu.Tree, model.treeList);
        Assert.NotNull(model.UserInfoModel);
    }

    [Fact]
    public void MenuPageModel_OnGetPartial_ReturnsMenuPartialView()
    {
        var model = new MenuPageModel(new FakeMenuProvider(), new FakeLoginProvider())
        {
            PageContext = new PageContext
            {
                ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
            }
        };

        var result = model.OnGetPartial();

        var partial = Assert.IsType<PartialViewResult>(result);
        Assert.Equal("Menu", partial.ViewName);
        Assert.NotNull(partial.ViewData);
    }

    [Fact]
    public void BasePageModel_OnGet_ZeroId_UsesDefaultId()
    {
        var menu = new FakeMenuProvider { DefaultId = 9 };
        var pages = new FakePageProvider { Page = null };
        var model = new BasePageModel(pages, menu, new FakeLoginProvider(), new FakeImageProvider());

        model.OnGet(0);

        Assert.Equal(9, menu.LastSelectedId);
        Assert.Equal(9, pages.LastGetPageId);
        Assert.Equal(0, model.PageId);
        Assert.Null(model.pageModel);
    }

    [Fact]
    public void BasePageModel_OnGet_PageFound_SetsTitleIdAndRelatedPages()
    {
        var pages = new FakePageProvider
        {
            Page = new PageContentModel { ContentTitle = "T", RelatedTags = "a b" },
            PagesByTag = new Dictionary<string, List<TeaserPageContentModel>>
            {
                ["a"] = new() { new TeaserPageContentModel { PageId = 1 }, new TeaserPageContentModel { PageId = 2 } },
                ["b"] = new()
            }
        };
        var menu = new FakeMenuProvider { DefaultId = 9 };
        var model = new BasePageModel(pages, menu, new FakeLoginProvider(), new FakeImageProvider());

        model.OnGet(3);

        Assert.Equal(3, menu.LastSelectedId);
        Assert.Equal("T", model.Title);
        Assert.Equal(3, model.PageId);
        Assert.Equal(2, model.relatedPages.Count);
    }

    [Fact]
    public void FullPageModel_Constructor_InitializesEmptySections()
    {
        var model = new FullPageModel(new FakePageProvider(), new FakeMenuProvider(), new FakeLoginProvider(), new FakeImageProvider());

        Assert.NotNull(model.articleSections);
        Assert.Empty(model.articleSections);
    }

    [Fact]
    public void FullPageModel_OnGet_LoadsSectionsAndSetsEditUrl()
    {
        var pages = new FakePageProvider
        {
            Page = new PageContentModel { ContentTitle = "T", RelatedTags = "x" },
            Sections = new List<ArticleSectionModel> { new(), new() }
        };
        var model = new FullPageModel(pages, new FakeMenuProvider(), new FakeLoginProvider(), new FakeImageProvider());

        model.OnGet(4);

        Assert.Equal(4, pages.LastSectionsPageId);
        Assert.Equal(2, model.articleSections.Count);
        Assert.Equal("/Editor/EditPage", model.EditUrl);
    }

    private sealed class FakePageProvider : IPageProvider
    {
        public PageContentModel? Page { get; set; } = new();
        public int LastGetPageId { get; private set; }
        public int LastSectionsPageId { get; private set; }
        public IList<ArticleSectionModel> Sections { get; set; } = new List<ArticleSectionModel>();
        public Dictionary<string, List<TeaserPageContentModel>> PagesByTag { get; set; } = new();

        public int GetMainPageId() => 1;

        public PageContentModel GetPage(int pageId)
        {
            LastGetPageId = pageId;
            return Page!;
        }

        public List<TeaserPageContentModel> GetPagesWithParentId(int parentId) => new();

        public List<TeaserPageContentModel> GetPagesWithTag(string tag) =>
            PagesByTag.TryGetValue(tag, out var p) ? p : new List<TeaserPageContentModel>();

        public List<TeaserPageContentModel> GetNewArticles(int maxArticles) => new();

        public List<string> GetRelatedTags(int pageId) => new();

        public IList<ArticleSectionModel> GetArticleSections(int pageId)
        {
            LastSectionsPageId = pageId;
            return Sections;
        }
    }

    private sealed class FakeMenuProvider : IMenuProvider
    {
        public int DefaultId { get; set; } = 1;
        public int LastSelectedId { get; private set; }
        public List<MenuItem> Items { get; } = new();
        public List<MenuItem> Tree { get; } = new();

        public int GetDefaultId() => DefaultId;

        public List<MenuItem> GetTree(int pageId) => Tree;

        public List<MenuItem> SelectItem(int selectedItemId)
        {
            LastSelectedId = selectedItemId;
            return Items;
        }
    }

    private sealed class FakeLoginProvider : ILoginProvider
    {
        public UserInfoModel GetLoginInfo() => new() { IsLoggedIn = false, UserAccessLevel = 0, Handle = string.Empty };

        public AccountData.ErrorCode LoginUser(string username, string password) => AccountData.ErrorCode.OK;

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
