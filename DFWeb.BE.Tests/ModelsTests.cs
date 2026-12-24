using DFWeb.BE.Models;
using Xunit;

namespace DFWeb.BE.Tests;

public class ModelsTests
{
    [Fact]
    public void ArticleSectionModel_RoundTrips()
    {
        var m = new ArticleSectionModel { ID = 1, PageId = 2, Text = "t", ImageId = 3, SortId = 4, Layout = 5 };
        Assert.Equal(1, m.ID);
        Assert.Equal(2, m.PageId);
        Assert.Equal("t", m.Text);
        Assert.Equal(3, m.ImageId);
        Assert.Equal(4, m.SortId);
        Assert.Equal(5, m.Layout);
    }

    [Fact]
    public void ImageModel_RoundTrips()
    {
        var m = new ImageModel { Id = 7, Filename = "a.png", Filedata = "data" };
        Assert.Equal(7, m.Id);
        Assert.Equal("a.png", m.Filename);
        Assert.Equal("data", m.Filedata);
    }

    [Fact]
    public void MenuItem_RoundTripsAndConstants()
    {
        var m = new MenuItem { ID = 1, ParentID = 2, Name = "n", IsPublished = true, MenuClass = "c", Width = 9 };
        Assert.Equal(1, m.ID);
        Assert.Equal(2, m.ParentID);
        Assert.Equal("n", m.Name);
        Assert.True(m.IsPublished);
        Assert.Equal("c", m.MenuClass);
        Assert.Equal(9, m.Width);
        Assert.Equal("selectedmenu", MenuItem.CLASS_SELECTED);
        Assert.Equal("selectedsubmenu", MenuItem.CLASS_SELECTED_SUB);
        Assert.Equal("menu", MenuItem.CLASS_MENU);
        Assert.Equal("submenu", MenuItem.CLASS_SUBMENU);
        Assert.Equal("menu_editor", MenuItem.CLASS_DRAFTMENU);
        Assert.Equal("submenu_editor", MenuItem.CLASS_DRAFTSUBMENU);
    }

    [Fact]
    public void TeaserPageContentModel_RoundTrips()
    {
        var m = new TeaserPageContentModel
        {
            PageId = 1, ParentId = 2, PromoText = "p", ContentTitle = "t", ImageId = 3,
            SortId = 4, Acl = 5, Tags = "x", LastUpdated = "now", IsEdit = true
        };
        Assert.Equal(1, m.PageId);
        Assert.Equal(2, m.ParentId);
        Assert.Equal("p", m.PromoText);
        Assert.Equal("t", m.ContentTitle);
        Assert.Equal(3, m.ImageId);
        Assert.Equal(4, m.SortId);
        Assert.Equal(5, m.Acl);
        Assert.Equal("x", m.Tags);
        Assert.Equal("now", m.LastUpdated);
        Assert.True(m.IsEdit);
    }

    [Fact]
    public void PageContentModel_RoundTripsAndInherits()
    {
        var m = new PageContentModel { ContentText = "c", Command = "cmd", RelatedTags = "r", PageId = 9 };
        Assert.IsAssignableFrom<TeaserPageContentModel>(m);
        Assert.Equal("c", m.ContentText);
        Assert.Equal("cmd", m.Command);
        Assert.Equal("r", m.RelatedTags);
        Assert.Equal(9, m.PageId);
    }

    [Fact]
    public void PageListModel_Defaults_AndRoundTrips()
    {
        var m = new PageListModel();
        Assert.NotNull(m.Pages);
        Assert.Empty(m.Pages);
        Assert.False(m.ShowEditor);
        m.Title = "t";
        m.RelatedTags = "r";
        m.ShowEditor = true;
        m.Pages.Add(new TeaserPageContentModel { PageId = 1 });
        Assert.Equal("t", m.Title);
        Assert.Equal("r", m.RelatedTags);
        Assert.True(m.ShowEditor);
        Assert.Single(m.Pages);
    }

    [Fact]
    public void TagModel_RoundTrips()
    {
        var m = new TagModel { id = 3, name = "tag" };
        Assert.Equal(3, m.id);
        Assert.Equal("tag", m.name);
    }

    [Fact]
    public void AccessLevel_ValuesAndOrder()
    {
        Assert.Equal(0, (int)AccessLevel.Public);
        Assert.Equal(1, (int)AccessLevel.Editor);
        Assert.Equal(2, (int)AccessLevel.Admin);
        Assert.True(AccessLevel.Admin >= AccessLevel.Editor);
        Assert.True(AccessLevel.Editor > AccessLevel.Public);
    }

    [Fact]
    public void UserInfoModel_RoundTrips()
    {
        var m = new UserInfoModel { IsLoggedIn = true, UserAccessLevel = 2, Handle = "h" };
        Assert.True(m.IsLoggedIn);
        Assert.Equal(2, m.UserAccessLevel);
        Assert.Equal("h", m.Handle);
    }

    [Fact]
    public void UserModel_RoundTrips()
    {
        var m = new UserModel { UserId = 1, Username = "u", Token = "t", IsLoggedIn = true, UserAccessLevel = AccessLevel.Editor };
        Assert.Equal(1, m.UserId);
        Assert.Equal("u", m.Username);
        Assert.Equal("t", m.Token);
        Assert.True(m.IsLoggedIn);
        Assert.Equal(AccessLevel.Editor, m.UserAccessLevel);
    }

    [Fact]
    public void UserErrorCode_ValuesInDeclaredOrder()
    {
        Assert.Equal(0, (int)UserModel.UserErrorCode.OK);
        Assert.Equal(1, (int)UserModel.UserErrorCode.UserDoesNotExist);
        Assert.Equal(2, (int)UserModel.UserErrorCode.UserExistsAlready);
        Assert.Equal(3, (int)UserModel.UserErrorCode.CodeError);
        Assert.Equal(4, (int)UserModel.UserErrorCode.WrongPassword);
        Assert.Equal(5, (int)UserModel.UserErrorCode.PinCodeDoesNotMatch);
        Assert.Equal(6, (int)UserModel.UserErrorCode.MustChangePassword);
        Assert.Equal(7, (int)UserModel.UserErrorCode.PasswordDoesNotMatch);
    }
}
