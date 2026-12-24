using DFWeb.BE.ConfigModel;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace DFWeb.BE.Tests;

public class ConfigModelTests
{
    [Fact]
    public void DatabaseConfig_RoundTrips()
    {
        var c = new DatabaseConfig { Server = "s", Port = 3306, Schema = "db", Username = "u", Password = "p" };
        Assert.Equal("s", c.Server);
        Assert.Equal(3306, c.Port);
        Assert.Equal("db", c.Schema);
        Assert.Equal("u", c.Username);
        Assert.Equal("p", c.Password);
    }

    [Fact]
    public void DatabaseConfig_BindsFromConfiguration()
    {
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Server"] = "host", ["Port"] = "3307", ["Schema"] = "sch", ["Username"] = "usr", ["Password"] = "pw"
        }).Build();
        var c = cfg.Get<DatabaseConfig>()!;
        Assert.Equal("host", c.Server);
        Assert.Equal(3307, c.Port);
        Assert.Equal("sch", c.Schema);
        Assert.Equal("usr", c.Username);
        Assert.Equal("pw", c.Password);
    }

    [Fact]
    public void AccountServerConfig_RoundTrips()
    {
        var c = new AccountServerConfig { Endpoint = "e", ClientId = "i", ClientSecret = "s", Scope = "read" };
        Assert.Equal("e", c.Endpoint);
        Assert.Equal("i", c.ClientId);
        Assert.Equal("s", c.ClientSecret);
        Assert.Equal("read", c.Scope);
    }

    [Fact]
    public void WebConfig_BindsAccountServerSection()
    {
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["AccountServer:Endpoint"] = "http://acc",
            ["AccountServer:ClientId"] = "id",
            ["AccountServer:ClientSecret"] = "secret",
            ["AccountServer:Scope"] = "read"
        }).Build();
        var c = cfg.Get<WebConfig>()!;
        Assert.NotNull(c.AccountServer);
        Assert.Equal("http://acc", c.AccountServer.Endpoint);
        Assert.Equal("id", c.AccountServer.ClientId);
        Assert.Equal("secret", c.AccountServer.ClientSecret);
        Assert.Equal("read", c.AccountServer.Scope);
    }
}
