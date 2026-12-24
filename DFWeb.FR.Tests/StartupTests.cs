using DarkFactorCoreNet;
using DFCommonLib.DataAccess;
using DFCommonLib.Utils;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace DFWeb.FR.Tests;

[Collection("DFServices")]
public class StartupTests
{
    [Fact]
    public void Constructor_RunsPatcher_AndExposesConfiguration()
    {
        var patcher = new FakePatcher();
        var startup = CreateStartup(patcher, out var configuration);

        Assert.Same(configuration, startup.Configuration);
        Assert.True(patcher.WaitCalled);
        Assert.True(patcher.RunCalled);
    }

    [Fact]
    public void ConfigureServices_RegistersExpectedServices()
    {
        var startup = CreateStartup(new FakePatcher(), out _);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IWebHostEnvironment>(new FakeEnv("Production"));

        startup.ConfigureServices(services);

        using var provider = services.BuildServiceProvider();
        Assert.NotNull(provider.GetService<IHttpContextAccessor>());
        Assert.NotNull(provider.GetService<Microsoft.AspNetCore.Session.ISessionStore>());
        Assert.NotNull(provider.GetService<Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Builder.SessionOptions>>());
        Assert.NotNull(provider.GetService<Microsoft.AspNetCore.Mvc.RazorPages.IPageActivatorProvider>());
        Assert.NotNull(provider.GetService<Swashbuckle.AspNetCore.Swagger.ISwaggerProvider>());
        var session = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<SessionOptions>>().Value;
        Assert.Equal(TimeSpan.FromMinutes(20), session.IdleTimeout);
        Assert.True(session.Cookie.IsEssential);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public void Configure_BuildsPipeline(string environmentName)
    {
        var startup = CreateStartup(new FakePatcher(), out _);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<Microsoft.Extensions.Hosting.IHostEnvironment>(new FakeEnv(environmentName));
        services.AddSingleton<System.Diagnostics.DiagnosticListener>(new System.Diagnostics.DiagnosticListener("test"));
        services.AddSingleton<System.Diagnostics.DiagnosticSource>(sp => sp.GetRequiredService<System.Diagnostics.DiagnosticListener>());
        services.AddSingleton<IWebHostEnvironment>(new FakeEnv(environmentName));
        startup.ConfigureServices(services);

        using var provider = services.BuildServiceProvider();
        var app = new ApplicationBuilder(provider);

        startup.Configure(app, new FakeEnv(environmentName));

        Assert.NotNull(app.Build());
    }

    private static Startup CreateStartup(FakePatcher patcher, out IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IStartupDatabasePatcher>(patcher);
        DFServices.Create(services);

        configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Key"] = "Value" })
            .Build();
        return new Startup(configuration);
    }

    private sealed class FakePatcher : IStartupDatabasePatcher
    {
        public bool WaitCalled { get; private set; }
        public bool RunCalled { get; private set; }

        public void WaitForConnection(int timeoutSeconds) { }

        public void WaitForConnection() => WaitCalled = true;

        public bool RunPatcher()
        {
            RunCalled = true;
            return true;
        }
    }

    private sealed class FakeEnv : IWebHostEnvironment
    {
        public FakeEnv(string name)
        {
            EnvironmentName = name;
            WebRootFileProvider = new NullFileProvider();
            ContentRootFileProvider = new NullFileProvider();
        }

        public string ApplicationName { get; set; } = typeof(StartupTests).Assembly.GetName().Name!;
        public IFileProvider WebRootFileProvider { get; set; }
        public string WebRootPath { get; set; } = AppContext.BaseDirectory;
        public string EnvironmentName { get; set; }
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; }
    }
}
