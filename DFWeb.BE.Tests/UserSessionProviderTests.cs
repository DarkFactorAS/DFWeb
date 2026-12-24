using System.Diagnostics.CodeAnalysis;
using DFWeb.BE.Models;
using DFWeb.BE.Provider;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace DFWeb.BE.Tests;

public class UserSessionProviderTests
{
    private static (UserSessionProvider provider, FakeSession session) Create()
    {
        var session = new FakeSession();
        var context = new DefaultHttpContext { Session = session };
        return (new UserSessionProvider(new HttpContextAccessor { HttpContext = context }), session);
    }

    private static UserModel User(AccessLevel level, bool loggedIn = true) => new()
    {
        Username = "bob",
        Token = "tok",
        IsLoggedIn = loggedIn,
        UserAccessLevel = level
    };

    [Fact]
    public void SetUser_GetUser_RoundTrips()
    {
        var (p, _) = Create();
        p.SetUser(User(AccessLevel.Admin));

        var user = p.GetUser();

        Assert.NotNull(user);
        Assert.Equal("bob", user!.Username);
        Assert.Equal("tok", user.Token);
        Assert.True(user.IsLoggedIn);
        Assert.Equal(AccessLevel.Admin, user.UserAccessLevel);
        Assert.Equal("bob", p.GetUsername());
        Assert.Equal("tok", p.GetToken());
    }

    [Fact]
    public void GetUser_NoToken_ReturnsNull()
    {
        var (p, _) = Create();

        Assert.Null(p.GetUser());
    }

    [Fact]
    public void GetUser_MissingAccessLevel_DefaultsToPublic()
    {
        var (p, session) = Create();
        p.SetUser(User(AccessLevel.Editor));
        session.RemoveWhere(k => k.Contains("AccessLevel"));

        Assert.Equal(AccessLevel.Public, p.GetUser()!.UserAccessLevel);
    }

    [Fact]
    public void IsLoggedIn_ReflectsStoredValue()
    {
        var (p, _) = Create();
        Assert.False(p.IsLoggedIn());

        p.SetUser(User(AccessLevel.Public, false));
        Assert.False(p.IsLoggedIn());

        p.SetUser(User(AccessLevel.Public, true));
        Assert.True(p.IsLoggedIn());
    }

    [Theory]
    [InlineData(AccessLevel.Public, false)]
    [InlineData(AccessLevel.Editor, true)]
    [InlineData(AccessLevel.Admin, true)]
    public void CanEditPage_DependsOnAccessLevel(AccessLevel level, bool expected)
    {
        var (p, _) = Create();
        p.SetUser(User(level));

        Assert.Equal(expected, p.CanEditPage());
    }

    [Fact]
    public void CanEditPage_NotLoggedIn_ReturnsFalse()
    {
        var (p, _) = Create();
        p.SetUser(User(AccessLevel.Admin, false));

        Assert.False(p.CanEditPage());
    }

    [Fact]
    public void CanEditPage_LoggedInWithoutAccessLevel_ReturnsFalse()
    {
        var (p, session) = Create();
        p.SetUser(User(AccessLevel.Admin));
        session.RemoveWhere(k => k.Contains("AccessLevel"));

        Assert.False(p.CanEditPage());
    }

    [Fact]
    public void RemoveSession_ClearsUser()
    {
        var (p, _) = Create();
        p.SetUser(User(AccessLevel.Editor));

        p.RemoveSession();

        Assert.Null(p.GetUser());
        Assert.Null(p.GetUsername());
        Assert.False(p.IsLoggedIn());
        Assert.False(p.CanEditPage());
    }

    private sealed class FakeSession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = new();

        public bool IsAvailable => true;
        public string Id => "test";
        public IEnumerable<string> Keys => _store.Keys;

        public void RemoveWhere(Func<string, bool> predicate)
        {
            foreach (var key in _store.Keys.Where(predicate).ToList())
            {
                _store.Remove(key);
            }
        }

        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value) => _store.TryGetValue(key, out value);
        public void Set(string key, byte[] value) => _store[key] = value;
        public void Remove(string key) => _store.Remove(key);
        public void Clear() => _store.Clear();
    }
}
