using System;
using System.Collections.Generic;
using DFWeb.BE.Models;
using DFWeb.BE.Provider;
using DFWeb.BE.Repository;
using Xunit;

namespace DFWeb.BE.Tests;

public class EditPageProviderTests
{
    [Fact]
    public void SaveFullPage_UpdatesEditableFieldsAndPersistsPage()
    {
        var storedPage = new PageContentModel
        {
            PageId = 7,
            ParentId = 3,
            ImageId = 12,
            SortId = 4,
            Acl = 1,
            ContentTitle = "Original title",
            ContentText = "Original body",
            PromoText = "Original promo",
            Tags = "old",
            RelatedTags = "older"
        };
        var pageProvider = new FakePageProvider { StoredPage = storedPage };
        var pageRepository = new FakePageRepository { StoredPage = storedPage };
        var editRepository = new FakeEditPageRepository();
        var provider = new EditPageProvider(
            pageProvider,
            editRepository,
            new FakeUserSessionProvider(),
            new FakeLoginRepository(),
            pageRepository);

        var page = new PageContentModel
        {
            PageId = 7,
            ContentTitle = "Updated title",
            ContentText = "Updated body",
            PromoText = "Updated promo",
            Tags = "tag-a,tag-b",
            RelatedTags = "related-a"
        };

        var saved = provider.SaveFullPage(page);

        Assert.True(saved);
        Assert.NotNull(editRepository.SavedPage);
        Assert.Same(storedPage, editRepository.SavedPage);
        Assert.Equal("Updated title", editRepository.SavedPage!.ContentTitle);
        Assert.Equal("Updated body", editRepository.SavedPage.ContentText);
        Assert.Equal("Updated promo", editRepository.SavedPage.PromoText);
        Assert.Equal("tag-a,tag-b", editRepository.SavedPage.Tags);
        Assert.Equal("related-a", editRepository.SavedPage.RelatedTags);
        Assert.Equal(3, editRepository.SavedPage.ParentId);
        Assert.Equal(12, editRepository.SavedPage.ImageId);
        Assert.Equal(4, editRepository.SavedPage.SortId);
        Assert.Equal(1, editRepository.SavedPage.Acl);
    }

    [Fact]
    public void SaveFullPage_ReturnsFalseWhenUserCannotEditPage()
    {
        var storedPage = new PageContentModel { PageId = 7 };
        var editRepository = new FakeEditPageRepository();
        var provider = new EditPageProvider(
            new FakePageProvider { StoredPage = storedPage },
            editRepository,
            new FakeUserSessionProvider { CanEdit = false },
            new FakeLoginRepository(),
            new FakePageRepository { StoredPage = storedPage });

        var saved = provider.SaveFullPage(new PageContentModel { PageId = 7, ContentTitle = "Updated title" });

        Assert.False(saved);
        Assert.Null(editRepository.SavedPage);
    }

    private static (EditPageProvider provider, FakePageProvider pageProvider, FakePageRepository pageRepo, FakeEditPageRepository editRepo, FakeUserSessionProvider session) Create(bool canEdit = true)
    {
        var pageProvider = new FakePageProvider();
        var pageRepo = new FakePageRepository();
        var editRepo = new FakeEditPageRepository();
        var session = new FakeUserSessionProvider { CanEdit = canEdit };
        var provider = new EditPageProvider(pageProvider, editRepo, session, new FakeLoginRepository(), pageRepo);
        return (provider, pageProvider, pageRepo, editRepo, session);
    }

    [Fact]
    public void AllMethods_ReturnFalseWhenUserCannotEdit()
    {
        var (p, _, _, repo, _) = Create(false);
        var section = new ArticleSectionModel { ID = 1, PageId = 1 };
        var teaser = new TeaserPageContentModel { PageId = 1 };

        Assert.False(p.CanEditPage());
        Assert.False(p.CreatePage(1, "t"));
        Assert.False(p.SaveMainPage(new PageContentModel { PageId = 1 }));
        Assert.False(p.CreateChildPage(1, "t"));
        Assert.False(p.CreateArticleSection(1, "t", "c"));
        Assert.False(p.UpdateArticleSection(section));
        Assert.False(p.DeleteArticleSection(section));
        Assert.False(p.ChangeSectionLayout(1, 1));
        Assert.False(p.MovePageUp(teaser));
        Assert.False(p.MovePageDown(teaser));
        Assert.False(p.AddImage(1, 1));
        Assert.False(p.AddImageToSection(1, 1));
        Assert.False(p.DeletePage(1));
        Assert.False(p.ChangeAccess(1, 1));
        Assert.Equal(0, repo.CallCount);
    }

    [Fact]
    public void CreatePage_PageFound_CreatesChildUnderPageParent()
    {
        var (p, pageProvider, _, repo, _) = Create();
        pageProvider.StoredPage = new PageContentModel { PageId = 5, ParentId = 9 };
        repo.CreatePageResult = true;

        Assert.True(p.CreatePage(5, "New"));
        Assert.Equal(9, repo.CreatedParentId);
        Assert.Equal("New", repo.CreatedTitle);
    }

    [Fact]
    public void CreatePage_PageMissing_ReturnsFalse()
    {
        var (p, pageProvider, _, repo, _) = Create();
        pageProvider.StoredPage = null;

        Assert.False(p.CreatePage(5, "New"));
        Assert.Equal(0, repo.CallCount);
    }

    [Fact]
    public void SaveMainPage_PageFound_CopiesFieldsAndSaves()
    {
        var (p, _, pageRepo, repo, _) = Create();
        var stored = new PageContentModel { PageId = 2, ContentTitle = "old" };
        pageRepo.StoredPage = stored;
        repo.SaveResult = true;

        var ok = p.SaveMainPage(new PageContentModel { PageId = 2, ContentTitle = "new", Acl = 2, RelatedTags = "r" });

        Assert.True(ok);
        Assert.Same(stored, repo.SavedPage);
        Assert.Equal("new", stored.ContentTitle);
        Assert.Equal(2, stored.Acl);
        Assert.Equal("r", stored.RelatedTags);
    }

    [Fact]
    public void SaveMainPage_PageMissing_ReturnsFalse()
    {
        var (p, _, pageRepo, repo, _) = Create();
        pageRepo.StoredPage = null;

        Assert.False(p.SaveMainPage(new PageContentModel { PageId = 2 }));
        Assert.Null(repo.SavedPage);
    }

    [Fact]
    public void CreateChildPage_EmptyList_UsesSortIdZero()
    {
        var (p, pageProvider, _, repo, _) = Create();
        pageProvider.Children = new List<TeaserPageContentModel>();
        repo.CreatePageResult = true;

        Assert.True(p.CreateChildPage(3, "Child"));
        Assert.Equal(0, repo.CreatedSortId);
        Assert.Equal(3, repo.CreatedParentId);
    }

    [Fact]
    public void CreateChildPage_WithChildren_UsesLastSortId()
    {
        var (p, pageProvider, _, repo, _) = Create();
        pageProvider.Children = new List<TeaserPageContentModel>
        {
            new() { PageId = 1, SortId = 7 },
            new() { PageId = 2, SortId = 3 }
        };

        p.CreateChildPage(3, "Child");

        Assert.Equal(7, repo.CreatedSortId);
    }

    [Fact]
    public void CreateArticleSection_UsesMaxSortIdPlusOne()
    {
        var (p, _, _, repo, _) = Create();
        repo.MaxSortId = 4;
        repo.CreateSectionResult = true;

        Assert.True(p.CreateArticleSection(8, "t", "c"));
        Assert.Equal(5, repo.CreatedSectionSortId);
    }

    [Fact]
    public void UpdateArticleSection_InvalidIds_ReturnFalse()
    {
        var (p, _, _, repo, _) = Create();

        Assert.False(p.UpdateArticleSection(new ArticleSectionModel { ID = 1, PageId = 0 }));
        Assert.False(p.UpdateArticleSection(new ArticleSectionModel { ID = 0, PageId = 1 }));
        Assert.Equal(0, repo.CallCount);
    }

    [Fact]
    public void UpdateArticleSection_NullText_BecomesEmptyAndSaves()
    {
        var (p, _, _, repo, _) = Create();
        repo.UpdateSectionResult = true;
        var section = new ArticleSectionModel { ID = 1, PageId = 1, Text = null };

        Assert.True(p.UpdateArticleSection(section));
        Assert.Equal("", section.Text);
    }

    [Fact]
    public void DeleteArticleSection_InvalidIds_ReturnFalse()
    {
        var (p, _, _, repo, _) = Create();

        Assert.False(p.DeleteArticleSection(new ArticleSectionModel { ID = 0, PageId = 1 }));
        Assert.False(p.DeleteArticleSection(new ArticleSectionModel { ID = 1, PageId = 0 }));
        Assert.Equal(0, repo.CallCount);
    }

    [Fact]
    public void DeleteArticleSection_Valid_Delegates()
    {
        var (p, _, _, repo, _) = Create();
        repo.DeleteSectionResult = true;

        Assert.True(p.DeleteArticleSection(new ArticleSectionModel { ID = 1, PageId = 1 }));
    }

    [Fact]
    public void ChangeSectionLayout_AddImage_AddImageToSection_ChangeAccess_Delegate()
    {
        var (p, _, _, repo, _) = Create();
        repo.SimpleResult = true;

        Assert.True(p.ChangeSectionLayout(1, 2));
        Assert.True(p.AddImage(1, 2));
        Assert.True(p.AddImageToSection(1, 2));
        Assert.True(p.ChangeAccess(1, 2));
        Assert.Equal(4, repo.CallCount);
    }

    [Fact]
    public void MovePageUp_And_Down_NullPage_ReturnFalse()
    {
        var (p, _, _, _, _) = Create();

        Assert.False(p.MovePageUp(null!));
        Assert.False(p.MovePageDown(null!));
    }

    [Fact]
    public void MovePageUp_And_Down_NoSwapCandidate_ReturnFalse()
    {
        var (p, pageProvider, _, _, _) = Create();
        var page = new TeaserPageContentModel { PageId = 1, SortId = 5 };
        pageProvider.Children = new List<TeaserPageContentModel> { page };

        Assert.False(p.MovePageUp(page));
        Assert.False(p.MovePageDown(page));
    }

    [Fact]
    public void MovePageUp_SwapsSortIds()
    {
        var (p, pageProvider, pageRepo, repo, _) = Create();
        var a = new TeaserPageContentModel { PageId = 1, SortId = 1 };
        var b = new TeaserPageContentModel { PageId = 2, SortId = 2 };
        pageProvider.Children = new List<TeaserPageContentModel> { a, b };
        pageRepo.Pages[1] = new PageContentModel { PageId = 1, SortId = 1 };
        pageRepo.Pages[2] = new PageContentModel { PageId = 2, SortId = 2 };
        repo.SaveResult = true;

        Assert.True(p.MovePageUp(b));
        Assert.Equal(2, repo.SavedPages.Count);
        Assert.Equal(1, pageRepo.Pages[2].SortId);
        Assert.Equal(2, pageRepo.Pages[1].SortId);
    }

    [Fact]
    public void MovePageDown_SwapsSortIds_AndReportsSaveFailure()
    {
        var (p, pageProvider, pageRepo, repo, _) = Create();
        var a = new TeaserPageContentModel { PageId = 1, SortId = 1 };
        var b = new TeaserPageContentModel { PageId = 2, SortId = 2 };
        pageProvider.Children = new List<TeaserPageContentModel> { a, b };
        pageRepo.Pages[1] = new PageContentModel { PageId = 1, SortId = 1 };
        pageRepo.Pages[2] = new PageContentModel { PageId = 2, SortId = 2 };
        repo.SaveResult = false;

        Assert.False(p.MovePageDown(a));
        Assert.Equal(2, pageRepo.Pages[1].SortId);
        Assert.Equal(1, pageRepo.Pages[2].SortId);
    }

    [Fact]
    public void DeletePage_WithChildren_ReturnsFalse()
    {
        var (p, _, pageRepo, repo, _) = Create();
        pageRepo.Children = new List<TeaserPageContentModel> { new() { PageId = 2 } };
        repo.SimpleResult = true;

        Assert.False(p.DeletePage(1));
        Assert.Equal(0, repo.CallCount);
    }

    [Fact]
    public void DeletePage_NoChildren_Deletes()
    {
        var (p, _, _, repo, _) = Create();
        repo.SimpleResult = true;

        Assert.True(p.DeletePage(1));
    }

    private sealed class FakePageProvider : IPageProvider
    {
        public PageContentModel? StoredPage { get; set; } = new();
        public List<TeaserPageContentModel> Children { get; set; } = new();

        public int GetMainPageId() => 0;

        public PageContentModel GetPage(int pageId) => StoredPage!;

        public List<TeaserPageContentModel> GetPagesWithParentId(int parentId) => Children;

        public List<TeaserPageContentModel> GetPagesWithTag(string tag) => new();

        public List<TeaserPageContentModel> GetNewArticles(int maxArticles) => new();

        public List<string> GetRelatedTags(int pageId) => new();

        public IList<ArticleSectionModel> GetArticleSections(int pageId) => new List<ArticleSectionModel>();
    }

    private sealed class FakePageRepository : IPageRepository
    {
        public PageContentModel? StoredPage { get; set; } = new();
        public Dictionary<int, PageContentModel> Pages { get; } = new();
        public List<TeaserPageContentModel> Children { get; set; } = new();

        public int GetMainPageId() => 0;

        public PageContentModel GetPage(int pageId) => Pages.TryGetValue(pageId, out var page) ? page : StoredPage!;

        public List<TeaserPageContentModel> GetPagesWithParentId(int parentId) => Children;

        public List<TeaserPageContentModel> GetPagesWithTag(string tag) => new();

        public List<TeaserPageContentModel> GetNewArticles(int maxArticles) => new();

        public List<TagModel> GetTagsForPage(int pageId) => new();

        public List<string> GetRelatedTags(int pageId) => new();

        public IList<ArticleSectionModel> GetArticleSections(int pageId) => new List<ArticleSectionModel>();
    }

    private sealed class FakeEditPageRepository : IEditPageRepository
    {
        public PageContentModel? SavedPage { get; private set; }
        public List<PageContentModel> SavedPages { get; } = new();
        public int CallCount { get; private set; }
        public bool SaveResult { get; set; } = true;
        public bool CreatePageResult { get; set; }
        public bool CreateSectionResult { get; set; }
        public bool UpdateSectionResult { get; set; }
        public bool DeleteSectionResult { get; set; }
        public bool SimpleResult { get; set; }
        public int MaxSortId { get; set; }
        public int CreatedParentId { get; private set; }
        public string? CreatedTitle { get; private set; }
        public int CreatedSortId { get; private set; } = -1;
        public int CreatedSectionSortId { get; private set; } = -1;

        public bool SavePage(PageContentModel pageModel)
        {
            CallCount++;
            SavedPage = pageModel;
            SavedPages.Add(pageModel);
            return SaveResult;
        }

        public bool DeletePage(int pageId) { CallCount++; return SimpleResult; }

        public bool CreatePageWithParent(int parentPageId, string pageTotle, int sortId)
        {
            CallCount++;
            CreatedParentId = parentPageId;
            CreatedTitle = pageTotle;
            CreatedSortId = sortId;
            return CreatePageResult;
        }

        public int GetArticleSectionMaxSortId(int pageId) => MaxSortId;

        public bool CreateArticleSection(int pageId, string title, string content, int sortId)
        {
            CallCount++;
            CreatedSectionSortId = sortId;
            return CreateSectionResult;
        }

        public bool UpdateArticleSection(ArticleSectionModel articleSectionModel) { CallCount++; return UpdateSectionResult; }

        public bool DeleteArticleSection(ArticleSectionModel articleSectionModel) { CallCount++; return DeleteSectionResult; }

        public bool ChangeSectionLayout(int articleId, int layout) { CallCount++; return SimpleResult; }

        public bool AddImage(int pageID, uint imageId) { CallCount++; return SimpleResult; }

        public bool AddImageToSection(int sectionId, uint imageId) { CallCount++; return SimpleResult; }

        public bool ChangeAccess(int pageId, int accessLevel) { CallCount++; return SimpleResult; }
    }

    private sealed class FakeUserSessionProvider : IUserSessionProvider
    {
        public bool CanEdit { get; set; } = true;

        public void RemoveSession() { }

        public void SetUser(UserModel user) { }

        public UserModel GetUser() => new();

        public string GetUsername() => string.Empty;

        public string GetToken() => string.Empty;

        public bool IsLoggedIn() => true;

        public bool CanEditPage() => CanEdit;
    }

    private sealed class FakeLoginRepository : ILoginRepository
    {
        public AccessLevel GetAccessForUser(string username) => AccessLevel.Editor;
    }
}