using System.Net;
using MiniHttpServer.Framework.Context;

namespace MiniHttpServer.Framework.UnitTests.Context;

[TestClass]
public class CookieContextTests
{
    [TestMethod]
    public void Request_GetCookie_ReturnsValueOrNull()
    {
        InMemoryHttpContext context = InMemoryHttpContext.WithCookie("GET", "/x", "sessionId", "abc");

        Assert.AreEqual("abc", context.Request.GetCookie("sessionId"));
        Assert.IsNull(context.Request.GetCookie("other"));
    }

    [TestMethod]
    public void Request_CookieNames_AreCaseSensitive()
    {
        InMemoryHttpContext context = InMemoryHttpContext.WithCookie("GET", "/x", "sessionId", "abc");

        Assert.IsNull(context.Request.GetCookie("SESSIONID"));
    }

    [TestMethod]
    public void Request_IsSecureConnection_DefaultsToFalse()
    {
        Assert.IsFalse(InMemoryHttpContext.Get("/x").Request.IsSecureConnection);
    }

    [TestMethod]
    public void Response_SetCookie_StoresCookiesInOrder()
    {
        InMemoryHttpContext context = InMemoryHttpContext.Get("/x");

        context.Response.SetCookie(new Cookie("a", "1", "/"));
        context.Response.SetCookie(new Cookie("b", "2", "/") { HttpOnly = true });

        Assert.AreEqual(2, context.MemoryResponse.Cookies.Count);
        Assert.AreEqual("a", context.MemoryResponse.Cookies[0].Name);
        Assert.IsTrue(context.MemoryResponse.Cookies[1].HttpOnly);
    }

    [TestMethod]
    public void Response_SetCookie_Null_Throws()
    {
        AssertEx.Throws<ArgumentNullException>(() => InMemoryHttpContext.Get("/x").Response.SetCookie(null!));
    }
}
