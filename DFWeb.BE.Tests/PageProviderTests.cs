using DFWeb.BE.Models;
using DFWeb.BE.Provider;
using DFWeb.BE.Repository;
using Xunit;

namespace DFWeb.BE.Tests;

public class PageProviderTests
{
    [Fact]
    public void AllMethods_DelegateToRepository()
    {
        var repo = new FakePageRepository();
        var provider = new PageProvider(repo);

        Assert.Equal(42, provider.GetMainPageId());
        Assert.Same(repo.Page, provider.GetPage(1));
        Assert.Equal(1, repo.LastPageId);
        Assert.Same(repo.List, provider.GetPagesWithParentId(5));
        Assert.Equal(5, repo.LastParentId);
        Assert.Same(repo.List, provider.GetPagesWithTag("tag"));
        Assert.Equal("tag", repo.LastTag);
        Assert.Same(repo.List, provider.GetNewArticles(3));
        Assert.Equal(3, repo.LastMax);
        Assert.Same(repo.Tags, provider.GetRelatedTags(9));
        Assert.Equal(9, repo.LastRelatedPageId);
        Assert.Same(repo.Sections, provider.GetArticleSections(11));
        Assert.Equal(11, repo.LastSectionPageId);
    }

    private sealed class FakePageRepository : IPageRepository
    {
        public PageContentModel Page { get; } = new();
        public List<TeaserPageContentModel> List { get; } = new();
        public List<string> Tags { get; } = new();
        public IList<ArticleSectionModel> Sections { get; } = new List<ArticleSectionModel>();
        public int LastPageId, LastParentId, LastMax, LastRelatedPageId, LastSectionPageId;
        public string? LastTag;

        public int GetMainPageId() => 42;
        public PageContentModel GetPage(int pageId) { LastPageId = pageId; return Page; }
        public List<TeaserPageContentModel> GetPagesWithParentId(int parentId) { LastParentId = parentId; return List; }
        public List<TeaserPageContentModel> GetPagesWithTag(string tag) { LastTag = tag; return List; }
        public List<TeaserPageContentModel> GetNewArticles(int maxArticles) { LastMax = maxArticles; return List; }
        public List<TagModel> GetTagsForPage(int pageId) => new();
        public List<string> GetRelatedTags(int pageId) { LastRelatedPageId = pageId; return Tags; }
        public IList<ArticleSectionModel> GetArticleSections(int pageId) { LastSectionPageId = pageId; return Sections; }
    }
}
