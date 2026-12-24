using AccountClientModule.Client;
using AccountCommon.SharedModel;
using DFCommonLib.Config;
using DFCommonLib.Utils;
using DFWeb.BE.ConfigModel;
using DFWeb.BE.Models;
using DFWeb.BE.Provider;
using DFWeb.BE.Repository;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DFWeb.BE.Tests;

[Collection("DFServices")]
public class LoginProviderTests
{
    private static void SetupServices(AppSettings? settings)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfigurationHelper>(new FakeConfigurationHelper { Settings = settings! });
        DFServices.Create(services);
    }

    private static WebConfig ValidConfig() => new()
    {
        AccountServer = new AccountServerConfig
        {
            Endpoint = "http://account",
            ClientId = "id",
            ClientSecret = "secret",
            Scope = "scope"
        }
    };

    private sealed class Fixture
    {
        public FakeUserSessionProvider Session { get; } = new();
        public FakeAccountClient Client { get; } = new();
        public FakeLoginRepository Repo { get; } = new();
        public FakeCookieProvider Cookies { get; } = new();
        public LoginProvider Provider { get; }

        public Fixture(AppSettings? settings = null)
        {
            SetupServices(settings ?? ValidConfig());
            Provider = new LoginProvider(Session, Client, Repo, Cookies);
        }
    }

    [Fact]
    public void Constructor_SettingsNotWebConfig_SkipsAccountClientSetup()
    {
        var f = new Fixture(new AppSettings());

        Assert.Null(f.Client.Endpoint);
        Assert.False(f.Client.CredentialsSet);
    }

    [Fact]
    public void Constructor_AccountServerNull_Throws()
    {
        SetupServices(new WebConfig { AccountServer = null });

        Assert.Throws<InvalidOperationException>(() =>
            new LoginProvider(new FakeUserSessionProvider(), new FakeAccountClient(), new FakeLoginRepository(), new FakeCookieProvider()));
    }

    [Fact]
    public void Constructor_EmptyEndpoint_Throws()
    {
        SetupServices(new WebConfig { AccountServer = new AccountServerConfig { Endpoint = "" } });

        Assert.Throws<InvalidOperationException>(() =>
            new LoginProvider(new FakeUserSessionProvider(), new FakeAccountClient(), new FakeLoginRepository(), new FakeCookieProvider()));
    }

    [Fact]
    public void Constructor_ValidConfig_SetsEndpointAndCredentials()
    {
        var f = new Fixture();

        Assert.Equal("http://account", f.Client.Endpoint);
        Assert.Equal(("id", "secret", "scope"), f.Client.Credentials);
    }

    [Fact]
    public void GetLoginInfo_SessionUserPresent_ReturnsSessionUser()
    {
        var f = new Fixture();
        f.Session.User = new UserModel { Username = "bob", IsLoggedIn = true, UserAccessLevel = AccessLevel.Editor };

        var info = f.Provider.GetLoginInfo();

        Assert.True(info.IsLoggedIn);
        Assert.Equal("bob", info.Handle);
        Assert.Equal((int)AccessLevel.Editor, info.UserAccessLevel);
        Assert.Same(f.Session.User, f.Provider.GetLoggedInUser());
    }

    [Fact]
    public void GetLoginInfo_CookieTokenWithOkLogin_SetsSessionAndCookie()
    {
        var f = new Fixture();
        f.Cookies.Values["DFToken"] = "old";
        f.Client.TokenResult = new AccountData { errorCode = AccountData.ErrorCode.OK, nickname = "bob", token = "new" };
        f.Repo.Access = AccessLevel.Admin;

        var info = f.Provider.GetLoginInfo();

        Assert.True(info.IsLoggedIn);
        Assert.Equal("bob", info.Handle);
        Assert.Equal((int)AccessLevel.Admin, info.UserAccessLevel);
        Assert.Equal("old", f.Client.LastToken);
        Assert.Equal("bob", f.Session.SetUserValue!.Username);
        Assert.Equal("new", f.Cookies.Values["DFToken"]);
    }

    [Fact]
    public void GetLoginInfo_CookieTokenWithFailedLogin_ReturnsLoggedOutAndRemovesSession()
    {
        var f = new Fixture();
        f.Cookies.Values["DFToken"] = "old";
        f.Client.TokenResult = new AccountData { errorCode = AccountData.ErrorCode.TokenLoginError };

        var info = f.Provider.GetLoginInfo();

        Assert.False(info.IsLoggedIn);
        Assert.Equal(1, f.Session.RemoveCalls);
    }

    [Fact]
    public void GetLoginInfo_NoCookie_ReturnsLoggedOut()
    {
        var f = new Fixture();

        var info = f.Provider.GetLoginInfo();

        Assert.False(info.IsLoggedIn);
        Assert.Null(f.Client.LastToken);
    }

    [Fact]
    public void LoginUser_Ok_SetsSessionAndCookie()
    {
        var f = new Fixture();
        f.Client.LoginResult = new AccountData { errorCode = AccountData.ErrorCode.OK, nickname = "bob", token = "tok" };

        var result = f.Provider.LoginUser("u", "p");

        Assert.Equal(AccountData.ErrorCode.OK, result);
        Assert.Equal(("u", "p"), f.Client.LastLogin);
        Assert.Equal("tok", f.Session.SetUserValue!.Token);
        Assert.Equal("tok", f.Cookies.Values["DFToken"]);
        Assert.Contains("DFToken", f.Cookies.Removed);
    }

    [Fact]
    public void LoginUser_Failure_RemovesSession()
    {
        var f = new Fixture();
        f.Client.LoginResult = new AccountData { errorCode = AccountData.ErrorCode.WrongPassword };

        var result = f.Provider.LoginUser("u", "p");

        Assert.Equal(AccountData.ErrorCode.WrongPassword, result);
        Assert.Equal(1, f.Session.RemoveCalls);
        Assert.Null(f.Session.SetUserValue);
    }

    [Fact]
    public void Logout_RemovesSessionAndCookie()
    {
        var f = new Fixture();

        f.Provider.Logout();

        Assert.Equal(1, f.Session.RemoveCalls);
        Assert.Contains("DFToken", f.Cookies.Removed);
    }

    [Fact]
    public void ResetPasswordWithEmail_Ok_SetsEmailCookie()
    {
        var f = new Fixture();
        f.Client.ResetResult = Ok("m");

        var response = f.Provider.ResetPasswordWithEmail("a@b.c");

        Assert.Same(f.Client.ResetResult, response);
        Assert.Contains("DFResetToken", f.Cookies.Removed);
        Assert.Equal("a@b.c", f.Cookies.Values["DFResetEmail"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResetPasswordWithEmail_NotOkOrNull_DoesNotSetCookie(bool isNull)
    {
        var f = new Fixture();
        f.Client.ResetResult = isNull ? null : NotOk();

        var response = f.Provider.ResetPasswordWithEmail("a@b.c");

        Assert.Equal(f.Client.ResetResult, response);
        Assert.DoesNotContain("DFResetEmail", f.Cookies.Values.Keys);
    }

    [Fact]
    public void ResetPasswordWithCode_Ok_SetsTokenCookieFromMessage()
    {
        var f = new Fixture();
        f.Cookies.Values["DFResetEmail"] = "a@b.c";
        f.Client.CodeResult = Ok("reset-token");

        var response = f.Provider.ResetPasswordWithCode("123");

        Assert.Same(f.Client.CodeResult, response);
        Assert.Equal(("123", "a@b.c"), f.Client.LastCode);
        Assert.Equal("reset-token", f.Cookies.Values["DFResetToken"]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResetPasswordWithCode_NotOkOrNull_DoesNotSetCookie(bool isNull)
    {
        var f = new Fixture();
        f.Client.CodeResult = isNull ? null : NotOk();

        f.Provider.ResetPasswordWithCode("123");

        Assert.DoesNotContain("DFResetToken", f.Cookies.Values.Keys);
    }

    [Fact]
    public void ResetPasswordWithToken_Ok_RemovesBothCookies()
    {
        var f = new Fixture();
        f.Cookies.Values["DFResetToken"] = "rt";
        f.Client.TokenResetResult = Ok("done");

        var response = f.Provider.ResetPasswordWithToken("newpass");

        Assert.Same(f.Client.TokenResetResult, response);
        Assert.Equal(("rt", "newpass"), f.Client.LastTokenReset);
        Assert.Contains("DFResetEmail", f.Cookies.Removed);
        Assert.Contains("DFResetToken", f.Cookies.Removed);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResetPasswordWithToken_NotOkOrNull_KeepsCookies(bool isNull)
    {
        var f = new Fixture();
        f.Client.TokenResetResult = isNull ? null : NotOk();

        f.Provider.ResetPasswordWithToken("newpass");

        Assert.Empty(f.Cookies.Removed);
    }

    private static ReturnData Ok(string message) => new() { errorCode = (int)ReturnData.ReturnCode.OK, message = message };

    private static ReturnData NotOk() => new() { errorCode = (int)ReturnData.ReturnCode.ErrorInData, message = "bad" };

    private sealed class FakeConfigurationHelper : IConfigurationHelper
    {
        public AppSettings Settings { get; set; } = null!;
    }

    private sealed class FakeUserSessionProvider : IUserSessionProvider
    {
        public UserModel? User { get; set; }
        public UserModel? SetUserValue { get; private set; }
        public int RemoveCalls { get; private set; }

        public void RemoveSession() => RemoveCalls++;
        public void SetUser(UserModel user) => SetUserValue = user;
        public UserModel GetUser() => User!;
        public string GetUsername() => User?.Username ?? "";
        public string GetToken() => User?.Token ?? "";
        public bool IsLoggedIn() => User?.IsLoggedIn ?? false;
        public bool CanEditPage() => false;
    }

    private sealed class FakeLoginRepository : ILoginRepository
    {
        public AccessLevel Access { get; set; } = AccessLevel.Public;
        public AccessLevel GetAccessForUser(string username) => Access;
    }

    private sealed class FakeCookieProvider : ICookieProvider
    {
        public Dictionary<string, string> Values { get; } = new();
        public List<string> Removed { get; } = new();

        public string GetCookie(string key) => Values.TryGetValue(key, out var v) ? v : "";
        public void SetCookie(string key, string value) => Values[key] = value;

        public void RemoveCookie(string key)
        {
            Removed.Add(key);
            Values.Remove(key);
        }
    }

    private sealed class FakeAccountClient : IAccountClient
    {
        public string? Endpoint { get; private set; }
        public bool CredentialsSet { get; private set; }
        public (string?, string?, string?) Credentials { get; private set; }
        public AccountData TokenResult { get; set; } = new();
        public AccountData LoginResult { get; set; } = new();
        public ReturnData? ResetResult { get; set; }
        public ReturnData? CodeResult { get; set; }
        public ReturnData? TokenResetResult { get; set; }
        public string? LastToken { get; private set; }
        public (string?, string?) LastLogin { get; private set; }
        public (string?, string?) LastCode { get; private set; }
        public (string?, string?) LastTokenReset { get; private set; }

        public void SetEndpoint(string endpoint) => Endpoint = endpoint;
        public Task<DFCommonLib.HttpApi.WebAPIData> Ping() => Task.FromResult(new DFCommonLib.HttpApi.WebAPIData());

        public void SetAuthCredentials(string clientId, string clientSecret, string scope)
        {
            CredentialsSet = true;
            Credentials = (clientId, clientSecret, scope);
        }

        public AccountData LoginAccount(LoginData loginData)
        {
            LastLogin = (loginData.username, loginData.password);
            return LoginResult;
        }

        public AccountData LoginToken(LoginTokenData loginTokenData)
        {
            LastToken = loginTokenData.token;
            return TokenResult;
        }

        public AccountData LoginGameCenter(LoginGameCenterData loginGameCenterData) => new();
        public AccountData CreateAccount(CreateAccountData createAccountData) => new();
        public ReturnData ResetPasswordWithEmail(string email) => ResetResult!;

        public ReturnData ResetPasswordWithCode(string code, string email)
        {
            LastCode = (code, email);
            return CodeResult!;
        }

        public ReturnData ResetPasswordWithToken(string token, string password)
        {
            LastTokenReset = (token, password);
            return TokenResetResult!;
        }
    }
}
