using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Logging;
using MiniHttpServer.Framework.Routing;
using MiniHttpServer.ORM;
using MiniHttpServer.Services;
using MiniHttpServer.Services.Authentication;
using MiniHttpServer.UnitTests.Fakes;

namespace MiniHttpServer.UnitTests.Authentication;

/// <summary>
/// Сквозной сценарий через настоящие маршруты приложения и ControllersHandler:
/// вход → сеанс → Cookie → защищённая страница → выход → отказ в доступе.
/// </summary>
[TestClass]
public class AuthenticationScenarioTests
{
    private ManualTimeProvider _time = null!;
    private UserSessionService _sessions = null!;
    private ControllersHandler _handler = null!;

    [TestInitialize]
    public void Setup()
    {
        _time = new ManualTimeProvider();
        _sessions = new UserSessionService(timeProvider: _time);

        ServiceContainer services = new ServiceContainer()
            .AddSingleton<IUserSessionService>(_sessions)
            .AddSingleton<IEmailService>(new FakeEmailService())
            .AddSingleton<IServerLogger>(new ListLogger())
            .AddSingleton<IOrmContext>(new FakeOrmContext())
            .AddSingleton(new ServerSettings { TemplatesDirectoryPath = TestPaths.TemplatesDirectory() });

        RouteTable routes = RouteTable.FromAssemblies(typeof(AuthController).Assembly);
        _handler = new ControllersHandler(routes, services, new ListLogger());
    }

    private async Task<InMemoryHttpContext> Send(string method, string path, string? sessionId = null, string? form = null)
    {
        InMemoryHttpContext context = form == null
            ? new InMemoryHttpContext(InMemoryHttpRequest.Create(method, path))
            : InMemoryHttpContext.PostForm(path, form);

        if (sessionId != null)
        {
            ((InMemoryHttpRequest)context.Request).SetRequestCookie("sessionId", sessionId);
        }

        await _handler.HandleAsync(context);
        return context;
    }

    private async Task<string> LoginAsync()
    {
        InMemoryHttpContext login = await Send("POST", "/auth/login", form: "login=student&password=test123");
        Assert.AreEqual(200, login.MemoryResponse.StatusCode);
        return login.MemoryResponse.Cookies.Single().Value;
    }

    [TestMethod]
    public async Task FullScenario_LoginProfileLogoutDenied()
    {
        // 1. Без входа профиль закрыт.
        Assert.AreEqual(401, (await Send("GET", "/user/profile")).MemoryResponse.StatusCode);

        // 2. Вход создаёт сеанс и Cookie.
        string sessionId = await LoginAsync();
        Assert.AreEqual(AuthController.DemoUserId, _sessions.GetUserId(sessionId));

        // 3. С Cookie профиль открывается.
        InMemoryHttpContext profile = await Send("GET", "/user/profile", sessionId);
        Assert.AreEqual(200, profile.MemoryResponse.StatusCode);

        // 4. Выход удаляет сеанс.
        InMemoryHttpContext logout = await Send("POST", "/auth/logout", sessionId, "x=1");
        Assert.AreEqual(200, logout.MemoryResponse.StatusCode);
        Assert.IsNull(_sessions.GetUserId(sessionId));

        // 5. Старая Cookie больше не действует.
        Assert.AreEqual(401, (await Send("GET", "/user/profile", sessionId)).MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task Profile_WithUnknownSessionId_Returns401()
    {
        Assert.AreEqual(401, (await Send("GET", "/user/profile", "deadbeef")).MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task Profile_WithExpiredSession_Returns401()
    {
        string sessionId = await LoginAsync();

        _time.Advance(UserSessionService.DefaultLifetime + TimeSpan.FromSeconds(1));

        Assert.AreEqual(401, (await Send("GET", "/user/profile", sessionId)).MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task WrongPassword_Returns401_AndProfileStaysClosed()
    {
        InMemoryHttpContext login = await Send("POST", "/auth/login", form: "login=student&password=bad");

        Assert.AreEqual(401, login.MemoryResponse.StatusCode);
        Assert.AreEqual(0, login.MemoryResponse.Cookies.Count);
        Assert.AreEqual(401, (await Send("GET", "/user/profile")).MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task Login_MissingFormField_Returns400()
    {
        InMemoryHttpContext login = await Send("POST", "/auth/login", form: "login=student");

        Assert.AreEqual(400, login.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task Login_ViaGet_Returns405()
    {
        Assert.AreEqual(405, (await Send("GET", "/auth/login")).MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task PublicRoutes_StayOpenWithoutLogin()
    {
        Assert.AreEqual(200, (await Send("GET", "/cookie/get")).MemoryResponse.StatusCode);
        Assert.AreEqual(200, (await Send("GET", "/user/list")).MemoryResponse.StatusCode);
        Assert.AreEqual(200, (await Send("GET", "/test/hello")).MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task TwoUsersOfTheSameAccount_HaveIndependentSessions()
    {
        string first = await LoginAsync();
        string second = await LoginAsync();

        await Send("POST", "/auth/logout", first, "x=1");

        Assert.AreEqual(401, (await Send("GET", "/user/profile", first)).MemoryResponse.StatusCode);
        Assert.AreEqual(200, (await Send("GET", "/user/profile", second)).MemoryResponse.StatusCode);
    }

    // ---------- Атрибут на реальных контроллерах ----------

    [TestMethod]
    public void UserProfile_IsProtected_ButOtherActionsAreNot()
    {
        Type type = typeof(UserController);

        Assert.IsTrue(AuthorizationPolicy.IsRequired(type, type.GetMethod(nameof(UserController.Profile))!));
        Assert.IsFalse(AuthorizationPolicy.IsRequired(type, type.GetMethod(nameof(UserController.List))!));
    }

    [TestMethod]
    public void AuthAndCookieControllers_AreOpen()
    {
        Assert.IsFalse(AuthorizationPolicy.IsRequired(typeof(AuthController), typeof(AuthController).GetMethod(nameof(AuthController.Login))!));
        Assert.IsFalse(AuthorizationPolicy.IsRequired(typeof(CookieController), typeof(CookieController).GetMethod(nameof(CookieController.Set))!));
    }
}
