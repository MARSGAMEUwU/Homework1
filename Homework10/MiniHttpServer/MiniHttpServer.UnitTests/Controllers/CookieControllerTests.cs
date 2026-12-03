using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.UnitTests.Controllers;

[TestClass]
public class CookieControllerTests
{
    private static async Task<(InMemoryHttpResponse Response, InMemoryHttpContext Context)> Run(
        InMemoryHttpContext context, Func<CookieController, IHttpResult> action)
    {
        var controller = new CookieController();
        controller.Initialize(context);
        await action(controller).ExecuteAsync(context.MemoryResponse);
        return (context.MemoryResponse, context);
    }

    [TestMethod]
    public async Task Set_AddsHttpOnlyCookieForHalfAnHour()
    {
        var (response, _) = await Run(InMemoryHttpContext.Get("/cookie/set"), c => c.Set());

        var cookie = response.Cookies.Single();
        Assert.AreEqual("testCookie", cookie.Name);
        Assert.AreEqual("HelloWorld", cookie.Value);
        Assert.AreEqual("/", cookie.Path);
        Assert.IsTrue(cookie.HttpOnly);
        TimeSpan lifetime = cookie.Expires.ToUniversalTime() - DateTime.UtcNow;
        Assert.IsTrue(lifetime > TimeSpan.FromMinutes(29) && lifetime <= TimeSpan.FromMinutes(30));
        StringAssert.Contains(response.BodyText, "Cookie установлена");
    }

    [TestMethod]
    public async Task Set_SecureFlagFollowsConnection()
    {
        InMemoryHttpContext secure = InMemoryHttpContext.Get("/cookie/set");
        ((InMemoryHttpRequest)secure.Request).IsSecureConnection = true;

        var (secureResponse, _) = await Run(secure, c => c.Set());
        var (plainResponse, _) = await Run(InMemoryHttpContext.Get("/cookie/set"), c => c.Set());

        Assert.IsTrue(secureResponse.Cookies.Single().Secure);
        Assert.IsFalse(plainResponse.Cookies.Single().Secure);
    }

    [TestMethod]
    public async Task Get_WithCookie_ReturnsValue()
    {
        var (response, _) = await Run(InMemoryHttpContext.WithCookie("GET", "/cookie/get", "testCookie", "HelloWorld"), c => c.Get());

        Assert.AreEqual("{\"Value\":\"HelloWorld\"}", response.BodyText);
    }

    [TestMethod]
    public async Task Get_WithoutCookie_ReturnsNull()
    {
        var (response, _) = await Run(InMemoryHttpContext.Get("/cookie/get"), c => c.Get());

        Assert.AreEqual("{\"Value\":null}", response.BodyText);
    }

    [TestMethod]
    public async Task Delete_SendsExpiredCookie()
    {
        var (response, _) = await Run(InMemoryHttpContext.WithCookie("GET", "/cookie/delete", "testCookie", "x"), c => c.Delete());

        var cookie = response.Cookies.Single();
        Assert.AreEqual("testCookie", cookie.Name);
        Assert.AreEqual(string.Empty, cookie.Value);
        Assert.IsTrue(cookie.Expires.ToUniversalTime() < DateTime.UtcNow);
        StringAssert.Contains(response.BodyText, "Cookie удалена");
    }
}
