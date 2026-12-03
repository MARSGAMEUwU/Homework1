using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Routing;
using MiniHttpServer.Framework.UnitTests.Fakes;

namespace MiniHttpServer.Framework.UnitTests.Authentication;

[TestClass]
public class ControllersHandlerAuthorizationTests
{
    private ListLogger _logger = null!;
    private CallLog _log = null!;
    private FakeUserSessionService _sessions = null!;

    [TestInitialize]
    public void Setup()
    {
        _logger = new ListLogger();
        _log = new CallLog();
        _sessions = new FakeUserSessionService();
    }

    private ControllersHandler CreateHandler(bool registerSessions = true)
    {
        ServiceContainer services = new ServiceContainer().AddSingleton(_log);
        if (registerSessions)
        {
            services.AddSingleton<IUserSessionService>(_sessions);
        }

        var routes = RouteTable.FromTypes(new[] { typeof(MixedController), typeof(ClosedController) });
        return new ControllersHandler(routes, services, _logger);
    }

    private static InMemoryHttpContext WithSession(string method, string path, string? sessionId, string? form = null)
    {
        InMemoryHttpContext context = form == null
            ? new InMemoryHttpContext(InMemoryHttpRequest.Create(method, path))
            : InMemoryHttpContext.PostForm(path, form);

        if (sessionId != null)
        {
            ((InMemoryHttpRequest)context.Request).SetRequestCookie(AuthorizationPolicy.SessionCookieName, sessionId);
        }

        return context;
    }

    [TestMethod]
    public async Task OpenAction_WithoutSession_IsAvailable()
    {
        InMemoryHttpContext context = WithSession("GET", "/mixed/open", null);

        await CreateHandler().HandleAsync(context);

        Assert.AreEqual(200, context.MemoryResponse.StatusCode);
        CollectionAssert.AreEqual(new[] { "Open" }, _log.Calls);
    }

    [TestMethod]
    public async Task ProtectedAction_WithoutCookie_Returns401_AndDoesNotRunController()
    {
        InMemoryHttpContext context = WithSession("GET", "/mixed/secret", null);

        await CreateHandler().HandleAsync(context);

        Assert.AreEqual(401, context.MemoryResponse.StatusCode);
        Assert.IsTrue(context.MemoryResponse.IsClosed);
        Assert.AreEqual(0, _log.Calls.Count);
    }

    [TestMethod]
    public async Task ProtectedAction_UnknownSessionId_Returns401()
    {
        InMemoryHttpContext context = WithSession("GET", "/mixed/secret", "made-up-by-user");

        await CreateHandler().HandleAsync(context);

        Assert.AreEqual(401, context.MemoryResponse.StatusCode);
        Assert.AreEqual(0, _log.Calls.Count);
    }

    [TestMethod]
    public async Task ProtectedAction_ExpiredSession_Returns401()
    {
        string id = _sessions.CreateSession(1);
        _sessions.Expire(id);
        InMemoryHttpContext context = WithSession("GET", "/mixed/secret", id);

        await CreateHandler().HandleAsync(context);

        Assert.AreEqual(401, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task ProtectedAction_ValidSession_RunsController()
    {
        string id = _sessions.CreateSession(1);
        InMemoryHttpContext context = WithSession("GET", "/mixed/secret", id);

        await CreateHandler().HandleAsync(context);

        Assert.AreEqual(200, context.MemoryResponse.StatusCode);
        Assert.AreEqual("secret", context.MemoryResponse.BodyText);
        CollectionAssert.AreEqual(new[] { "Secret" }, _log.Calls);
    }

    [TestMethod]
    public async Task ProtectedAction_AfterSessionRemoved_Returns401()
    {
        string id = _sessions.CreateSession(1);
        _sessions.RemoveSession(id);
        InMemoryHttpContext context = WithSession("GET", "/mixed/secret", id);

        await CreateHandler().HandleAsync(context);

        Assert.AreEqual(401, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task AttributeOnClass_ProtectsAllItsActions()
    {
        InMemoryHttpContext denied = WithSession("GET", "/closed/index", null);
        string id = _sessions.CreateSession(1);
        InMemoryHttpContext allowed = WithSession("GET", "/closed/index", id);

        ControllersHandler handler = CreateHandler();
        await handler.HandleAsync(denied);
        await handler.HandleAsync(allowed);

        Assert.AreEqual(401, denied.MemoryResponse.StatusCode);
        Assert.AreEqual(200, allowed.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task ProtectedAction_WithBadParameters_StillReturns401NotBadRequest()
    {
        // Проверка входа выполняется раньше разбора параметров: аноним не узнаёт ничего о методе.
        InMemoryHttpContext context = WithSession("POST", "/mixed/secretform", null, "number=abc");

        await CreateHandler().HandleAsync(context);

        Assert.AreEqual(401, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task ProtectedPostAction_ValidSession_BindsParameters()
    {
        string id = _sessions.CreateSession(1);
        InMemoryHttpContext context = WithSession("POST", "/mixed/secretform", id, "number=5");

        await CreateHandler().HandleAsync(context);

        Assert.AreEqual("number 5", context.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task ProtectedAction_WrongHttpMethod_Returns405BeforeAuthorization()
    {
        InMemoryHttpContext context = WithSession("POST", "/mixed/secret", null, "x=1");

        await CreateHandler().HandleAsync(context);

        Assert.AreEqual(405, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task ProtectedAction_WithoutSessionService_Returns500_AndLogsMisconfiguration()
    {
        InMemoryHttpContext context = WithSession("GET", "/mixed/secret", "any");

        await CreateHandler(registerSessions: false).HandleAsync(context);

        Assert.AreEqual(500, context.MemoryResponse.StatusCode);
        Assert.AreEqual(0, _log.Calls.Count);
        Assert.IsTrue(_logger.Errors.Count > 0);
    }

    [TestMethod]
    public async Task OpenAction_WithoutSessionService_StillWorks()
    {
        InMemoryHttpContext context = WithSession("GET", "/mixed/open", null);

        await CreateHandler(registerSessions: false).HandleAsync(context);

        Assert.AreEqual(200, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task Controller_CanReadCurrentUser()
    {
        string id = _sessions.CreateSession(42);
        InMemoryHttpContext context = WithSession("GET", "/mixed/whoami", id);

        await CreateHandler().HandleAsync(context);

        Assert.AreEqual("user 42", context.MemoryResponse.BodyText);
    }
}
