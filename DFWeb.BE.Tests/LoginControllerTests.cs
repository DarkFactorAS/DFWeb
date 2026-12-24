using AccountCommon.SharedModel;
using DFCommonLib.Utils;
using DFWeb.BE.Api;
using DFWeb.BE.Models;
using DFWeb.BE.Provider;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DFWeb.BE.Tests;

public class LoginControllerTests
{
    [Fact]
    public void ChangePassStep1_EmptyEmail_RedirectsWithValidationMessage()
    {
        var provider = new FakeLoginProvider();
        var controller = new LoginController(provider);

        var result = controller.ChangePassStep1(string.Empty);

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/Login/ChangePassStep1?msg=Please+enter+a+valid+email+address", redirect.Url);
    }

    [Fact]
    public void ChangePassStep1_NullProviderResponse_RedirectsWithFailureMessage()
    {
        var provider = new FakeLoginProvider { ResetWithEmailResult = null };
        var controller = new LoginController(provider);

        var result = controller.ChangePassStep1("user@example.com");

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/Login/ChangePassStep1?msg=Unable+to+process+password+reset+request", redirect.Url);
    }

    [Fact]
    public void ChangePassStep2_EmptyCode_RedirectsWithValidationMessage()
    {
        var provider = new FakeLoginProvider();
        var controller = new LoginController(provider);

        var result = controller.ChangePassStep2(" ");

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/Login/ChangePassStep2?msg=Please+enter+your+security+code", redirect.Url);
    }

    [Fact]
    public void ChangePassStep3_WeakPassword_RedirectsWithPolicyMessage()
    {
        var provider = new FakeLoginProvider();
        var controller = new LoginController(provider);

        var result = controller.ChangePassStep3("weakpass", "weakpass");

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/Login/ChangePassStep3?msg=Password+must+be+at+least+8+characters+and+contain+at+least+2+digits", redirect.Url);
    }

    [Fact]
    public void ChangePassStep3_NullProviderResponse_RedirectsWithFailureMessage()
    {
        var provider = new FakeLoginProvider { ResetWithTokenResult = null };
        var controller = new LoginController(provider);

        var result = controller.ChangePassStep3("valid12x", "valid12x");

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Equal("/Login/ChangePassStep3?msg=Unable+to+set+a+new+password", redirect.Url);
    }

    [Theory]
    [InlineData(AccountData.ErrorCode.UserDoesNotExist, "/Login/LoginFailed")]
    [InlineData(AccountData.ErrorCode.WrongPassword, "/Login/LoginFailed")]
    [InlineData(AccountData.ErrorCode.OK, "/")]
    public void LoginUser_RedirectsByErrorCode(AccountData.ErrorCode code, string expected)
    {
        var provider = new FakeLoginProvider { LoginResult = code };
        var controller = new LoginController(provider);

        var result = controller.LoginUser("bob", "secret");

        Assert.Equal(expected, Assert.IsType<RedirectResult>(result).Url);
        Assert.Equal("bob", provider.LastUsername);
        Assert.Equal(DFCrypt.EncryptInput("secret"), provider.LastPassword);
    }

    [Fact]
    public void LoginUser_OtherErrorCode_RedirectsToRoot()
    {
        var other = Enum.GetValues<AccountData.ErrorCode>()
            .First(c => c != AccountData.ErrorCode.OK
                && c != AccountData.ErrorCode.UserDoesNotExist
                && c != AccountData.ErrorCode.WrongPassword);
        var controller = new LoginController(new FakeLoginProvider { LoginResult = other });

        var result = controller.LoginUser("bob", "secret");

        Assert.Equal("/", Assert.IsType<RedirectResult>(result).Url);
    }

    [Fact]
    public void LogoutUser_CallsLogoutAndRedirects()
    {
        var provider = new FakeLoginProvider();
        var controller = new LoginController(provider);

        var result = controller.LogoutUser();

        Assert.Equal("/", Assert.IsType<RedirectResult>(result).Url);
        Assert.Equal(1, provider.LogoutCount);
    }

    [Fact]
    public void ChangePassStep1_Ok_RedirectsToStep2()
    {
        var controller = new LoginController(new FakeLoginProvider());

        var result = controller.ChangePassStep1("user@example.com");

        Assert.Equal("/Login/ChangePassStep2", Assert.IsType<RedirectResult>(result).Url);
    }

    [Fact]
    public void ChangePassStep1_NotOk_RedirectsWithEncodedMessage()
    {
        var provider = new FakeLoginProvider { ResetWithEmailResult = Fail("bad email & more") };
        var controller = new LoginController(provider);

        var result = controller.ChangePassStep1("user@example.com");

        Assert.Equal("/Login/ChangePassStep1?msg=bad+email+%26+more", Assert.IsType<RedirectResult>(result).Url);
    }

    [Fact]
    public void ChangePassStep2_NullProviderResponse_RedirectsWithFailureMessage()
    {
        var provider = new FakeLoginProvider { ResetWithCodeResult = null };
        var controller = new LoginController(provider);

        var result = controller.ChangePassStep2("123");

        Assert.Equal("/Login/ChangePassStep2?msg=Unable+to+verify+security+code", Assert.IsType<RedirectResult>(result).Url);
    }

    [Fact]
    public void ChangePassStep2_Ok_RedirectsToStep3()
    {
        var controller = new LoginController(new FakeLoginProvider());

        var result = controller.ChangePassStep2("123");

        Assert.Equal("/Login/ChangePassStep3", Assert.IsType<RedirectResult>(result).Url);
    }

    [Fact]
    public void ChangePassStep2_NotOk_RedirectsWithEncodedMessage()
    {
        var provider = new FakeLoginProvider { ResetWithCodeResult = Fail("wrong code") };
        var controller = new LoginController(provider);

        var result = controller.ChangePassStep2("123");

        Assert.Equal("/Login/ChangePassStep2?msg=wrong+code", Assert.IsType<RedirectResult>(result).Url);
    }

    [Theory]
    [InlineData("abcdefg1", "abcdefg2")]
    [InlineData(null, "abcdefg1")]
    [InlineData("abcdefg1", null)]
    [InlineData("", "")]
    public void ChangePassStep3_MismatchOrEmpty_RedirectsWithMessage(string? p1, string? p2)
    {
        var controller = new LoginController(new FakeLoginProvider());

        var result = controller.ChangePassStep3(p1!, p2!);

        Assert.Equal("/Login/ChangePassStep3?msg=Passwords+do+not+match", Assert.IsType<RedirectResult>(result).Url);
    }

    [Fact]
    public void ChangePassStep3_Ok_LogsOutAndRedirectsToLogin()
    {
        var provider = new FakeLoginProvider();
        var controller = new LoginController(provider);

        var result = controller.ChangePassStep3("valid12x", "valid12x");

        Assert.Equal("/Admin/Login?msg=Password+changed+successfully", Assert.IsType<RedirectResult>(result).Url);
        Assert.Equal(1, provider.LogoutCount);
    }

    [Fact]
    public void ChangePassStep3_NotOk_RedirectsWithEncodedMessage()
    {
        var provider = new FakeLoginProvider { ResetWithTokenResult = Fail("token expired") };
        var controller = new LoginController(provider);

        var result = controller.ChangePassStep3("valid12x", "valid12x");

        Assert.Equal("/Login/ChangePassStep3?msg=token+expired", Assert.IsType<RedirectResult>(result).Url);
        Assert.Equal(0, provider.LogoutCount);
    }

    private static ReturnData Fail(string message) => new ReturnData
    {
        errorCode = (int)ReturnData.ReturnCode.OK + 1,
        message = message
    };

    private sealed class FakeLoginProvider : ILoginProvider
    {
        public ReturnData? ResetWithEmailResult { get; set; } = new ReturnData
        {
            errorCode = (int)ReturnData.ReturnCode.OK,
            message = string.Empty
        };

        public ReturnData? ResetWithCodeResult { get; set; } = new ReturnData
        {
            errorCode = (int)ReturnData.ReturnCode.OK,
            message = string.Empty
        };

        public ReturnData? ResetWithTokenResult { get; set; } = new ReturnData
        {
            errorCode = (int)ReturnData.ReturnCode.OK,
            message = string.Empty
        };

        public UserInfoModel GetLoginInfo() => new();

        public AccountData.ErrorCode LoginResult { get; set; } = AccountData.ErrorCode.OK;
        public string? LastUsername { get; private set; }
        public string? LastPassword { get; private set; }
        public int LogoutCount { get; private set; }

        public AccountData.ErrorCode LoginUser(string username, string password)
        {
            LastUsername = username;
            LastPassword = password;
            return LoginResult;
        }

        public void Logout() { LogoutCount++; }

        public ReturnData ResetPasswordWithEmail(string email) => ResetWithEmailResult!;

        public ReturnData ResetPasswordWithCode(string code) => ResetWithCodeResult!;

        public ReturnData ResetPasswordWithToken(string password) => ResetWithTokenResult!;
    }
}
