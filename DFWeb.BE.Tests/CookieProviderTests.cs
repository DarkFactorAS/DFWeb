using DFWeb.BE.Provider;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace DFWeb.BE.Tests;

public class CookieProviderTests
{
    private static (CookieProvider provider, DefaultHttpContext context) Create(string? cookieHeader = null)
    {
        var context = new DefaultHttpContext();
        if (cookieHeader != null)
        {
            context.Request.Headers["Cookie"] = cookieHeader;
        }
        return (new CookieProvider(new HttpContextAccessor { HttpContext = context }), context);
    }

    [Fact]
    public void GetCookie_ExistingCookie_ReturnsValue()
    {
        var (provider, _) = Create("DFToken=abc123");

        Assert.Equal("abc123", provider.GetCookie("DFToken"));
    }

    [Fact]
    public void GetCookie_MissingCookie_ReturnsEmptyString()
    {
        var (provider, _) = Create("Other=1");

        Assert.Equal("", provider.GetCookie("DFToken"));
    }

    [Fact]
    public void SetCookie_WritesSetCookieHeader()
    {
        var (provider, context) = Create();

        provider.SetCookie("DFToken", "abc");

        Assert.StartsWith("DFToken=abc", context.Response.Headers["Set-Cookie"].ToString());
    }

    [Fact]
    public void RemoveCookie_WritesExpiredSetCookieHeader()
    {
        var (provider, context) = Create();

        provider.RemoveCookie("DFToken");

        var header = context.Response.Headers["Set-Cookie"].ToString();
        Assert.StartsWith("DFToken=;", header);
        Assert.Contains("expires=", header);
    }
}
