using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Services.Authentication;
using MiniHttpServer.UnitTests.Fakes;

namespace MiniHttpServer.UnitTests.Authentication;

[TestClass]
public class AuthLoginLogoutTests
{
    private UserSessionService _sessions = null!;

    [TestInitialize]
    public void Setup() => _sessions = new UserSessionService();

    private AuthController CreateController(InMemoryHttpContext context, bool withSessions = true)
    {
        var services = new ServiceContainer();
        if (withSessions)
        {
            services.AddSingleton<IUserSessionService>(_sessions);
        }

        var controller = new AuthController(new FakeEmailService(), new ListLogger());
        controller.Initialize(context, services);
        return controller;
    }

    private static async Task Execute(IHttpResult result, InMemoryHttpContext context) =>
        await result.ExecuteAsync(context.MemoryResponse);

    // ---------- Login ----------

    [TestMethod]
    public async Task Login_CorrectCredentials_CreatesSessionAndSetsCookie()
    {
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/auth/login", "x=1");

        await Execute(CreateController(context).Login("student", "test123"), context);

        InMemoryHttpResponse response = context.MemoryResponse;
        Assert.AreEqual(200, response.StatusCode);
        StringAssert.Contains(response.BodyText, "\"Success\":true");
        var cookie = response.Cookies.Single();
        Assert.AreEqual("sessionId", cookie.Name);
        Assert.AreEqual("/", cookie.Path);
        Assert.IsTrue(cookie.HttpOnly);
        Assert.AreEqual(AuthController.DemoUserId, _sessions.GetUserId(cookie.Value));
    }

    [TestMethod]
    public async Task Login_Cookie_LivesAboutThirtyMinutes()
    {
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/auth/login", "x=1");

        await Execute(CreateController(context).Login("student", "test123"), context);

        TimeSpan lifetime = context.MemoryResponse.Cookies.Single().Expires.ToUniversalTime() - DateTime.UtcNow;
        Assert.IsTrue(lifetime > TimeSpan.FromMinutes(29) && lifetime <= TimeSpan.FromMinutes(30));
    }

    [TestMethod]
    public async Task Login_OverHttps_SetsSecureFlag()
    {
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/auth/login", "x=1");
        ((InMemoryHttpRequest)context.Request).IsSecureConnection = true;

        await Execute(CreateController(context).Login("student", "test123"), context);

        Assert.IsTrue(context.MemoryResponse.Cookies.Single().Secure);
    }

    [DataTestMethod]
    [DataRow("student", "wrong")]
    [DataRow("other", "test123")]
    [DataRow("", "")]
    [DataRow("STUDENT", "test123")]
    [DataRow("student", "TEST123")]
    [DataRow("student ", "test123")]
    public async Task Login_WrongCredentials_Returns401WithoutCookieAndSession(string login, string password)
    {
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/auth/login", "x=1");

        await Execute(CreateController(context).Login(login, password), context);

        Assert.AreEqual(401, context.MemoryResponse.StatusCode);
        StringAssert.Contains(context.MemoryResponse.BodyText, "\"Success\":false");
        Assert.AreEqual(0, context.MemoryResponse.Cookies.Count);
        Assert.AreEqual(0, _sessions.Count);
    }

    [TestMethod]
    public async Task Login_NullValues_AreTreatedAsWrongCredentials()
    {
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/auth/login", "x=1");

        await Execute(CreateController(context).Login(null!, null!), context);

        Assert.AreEqual(401, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task Login_ErrorMessage_DoesNotRevealWhichFieldIsWrong()
    {
        InMemoryHttpContext badLogin = InMemoryHttpContext.PostForm("/auth/login", "x=1");
        InMemoryHttpContext badPassword = InMemoryHttpContext.PostForm("/auth/login", "x=1");

        await Execute(CreateController(badLogin).Login("nobody", "test123"), badLogin);
        await Execute(CreateController(badPassword).Login("student", "nope"), badPassword);

        Assert.AreEqual(badLogin.MemoryResponse.BodyText, badPassword.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task Login_TwiceInARow_GivesDifferentSessions()
    {
        InMemoryHttpContext first = InMemoryHttpContext.PostForm("/auth/login", "x=1");
        InMemoryHttpContext second = InMemoryHttpContext.PostForm("/auth/login", "x=1");

        await Execute(CreateController(first).Login("student", "test123"), first);
        await Execute(CreateController(second).Login("student", "test123"), second);

        Assert.AreNotEqual(first.MemoryResponse.Cookies.Single().Value, second.MemoryResponse.Cookies.Single().Value);
    }

    [TestMethod]
    public async Task Login_WithExistingSession_ClosesOldSession()
    {
        string old = _sessions.CreateSession(AuthController.DemoUserId);
        InMemoryHttpContext context = InMemoryHttpContext.WithCookie("POST", "/auth/login", "sessionId", old);

        await Execute(CreateController(context).Login("student", "test123"), context);

        Assert.IsNull(_sessions.GetUserId(old));
        Assert.AreEqual(1, _sessions.Count);
    }

    [TestMethod]
    public void Login_WithoutSessionService_ThrowsInvalidOperation()
    {
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/auth/login", "x=1");
        AuthController controller = CreateController(context, withSessions: false);

        AssertEx.Throws<InvalidOperationException>(() => controller.Login("student", "test123"));
    }

    // ---------- Logout ----------

    [TestMethod]
    public async Task Logout_RemovesSessionAndExpiresCookie()
    {
        string id = _sessions.CreateSession(1);
        InMemoryHttpContext context = InMemoryHttpContext.WithCookie("POST", "/auth/logout", "sessionId", id);

        await Execute(CreateController(context).Logout(), context);

        Assert.AreEqual(200, context.MemoryResponse.StatusCode);
        StringAssert.Contains(context.MemoryResponse.BodyText, "\"Success\":true");
        Assert.IsNull(_sessions.GetUserId(id));
        var cookie = context.MemoryResponse.Cookies.Single();
        Assert.AreEqual("sessionId", cookie.Name);
        Assert.AreEqual(string.Empty, cookie.Value);
        Assert.IsTrue(cookie.Expires.ToUniversalTime() < DateTime.UtcNow);
    }

    [TestMethod]
    public async Task Logout_WithoutCookie_IsHarmless()
    {
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/auth/logout", "x=1");

        await Execute(CreateController(context).Logout(), context);

        Assert.AreEqual(200, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task Logout_DoesNotTouchOtherUsersSessions()
    {
        string mine = _sessions.CreateSession(1);
        string other = _sessions.CreateSession(2);
        InMemoryHttpContext context = InMemoryHttpContext.WithCookie("POST", "/auth/logout", "sessionId", mine);

        await Execute(CreateController(context).Logout(), context);

        Assert.AreEqual(2, _sessions.GetUserId(other));
    }
}
