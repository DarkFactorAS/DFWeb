using DFWeb.BE.Api;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DFWeb.BE.Tests;

public class MonitorControllerTests
{
    [Fact]
    public void Ping_ReturnsOkWithPong()
    {
        var controller = new MonitorController();

        var result = controller.Ping();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal("PONG", ok.Value);
    }
}
