using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Routing;
using MiniHttpServer.Framework.UnitTests.Fakes;

namespace MiniHttpServer.Framework.UnitTests.Handlers;

[TestClass]
public class ControllersHandlerTests
{
    private ListLogger _logger = null!;
    private RecordingHandler _next = null!;
    private ServiceContainer _services = null!;

    private ControllersHandler CreateHandler(long maxBody = 1024)
    {
        var routes = RouteTable.FromTypes(new[]
        {
            typeof(SampleController), typeof(StandaloneController), typeof(GreetingController), typeof(DisposableController)
        });

        var handler = new ControllersHandler(routes, _services, _logger, maxBody);
        handler.SetNext(_next);
        return handler;
    }

    [TestInitialize]
    public void Setup()
    {
        _logger = new ListLogger();
        _next = new RecordingHandler("next", handles: true);
        _services = new ServiceContainer().AddSingleton<IGreeter>(new Greeter());
    }

    [TestMethod]
    public async Task HandleAsync_GetAction_ReturnsHtmlAndClosesResponse()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/sample/index");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        InMemoryHttpResponse response = context.MemoryResponse;
        Assert.AreEqual(200, response.StatusCode);
        Assert.AreEqual("text/html; charset=utf-8", response.ContentType);
        Assert.AreEqual("<h1>index</h1>", response.BodyText);
        Assert.IsTrue(response.IsClosed);
        Assert.AreEqual(0, _next.Calls);
    }

    [TestMethod]
    public async Task HandleAsync_QueryParameters_AreBoundToArguments()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/sample/add?a=2&b=3");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual("5", context.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task HandleAsync_PostFormBody_IsBoundToArgumentsAndReturnsJson()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/sample/form", "name=Alex&age=20");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(200, context.MemoryResponse.StatusCode);
        Assert.AreEqual("application/json; charset=utf-8", context.MemoryResponse.ContentType);
        Assert.AreEqual("{\"name\":\"Alex\",\"age\":20}", context.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task HandleAsync_MissingParameter_Returns400WithoutCallingAction()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/sample/add?a=1");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(400, context.MemoryResponse.StatusCode);
        StringAssert.Contains(context.MemoryResponse.BodyText, "'b'");
        Assert.IsTrue(context.MemoryResponse.IsClosed);
    }

    [TestMethod]
    public async Task HandleAsync_InvalidNumberInQuery_Returns400()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/sample/add?a=abc&b=1");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(400, context.MemoryResponse.StatusCode);
        StringAssert.Contains(context.MemoryResponse.BodyText, "'a'");
    }

    [TestMethod]
    public async Task HandleAsync_InvalidNumberInBody_Returns400()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/sample/form", "name=Alex&age=old");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(400, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task HandleAsync_JsonBody_Returns415()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("POST", "/sample/form");
        request.SetBody("{\"name\":\"a\"}", "application/json");

        // Act
        var context = new InMemoryHttpContext(request);
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(415, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task HandleAsync_BodyAboveLimit_Returns413()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/sample/form", "name=" + new string('x', 200) + "&age=1");

        // Act
        await CreateHandler(maxBody: 50).HandleAsync(context);

        // Assert
        Assert.AreEqual(413, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task HandleAsync_WrongHttpMethod_Returns405WithAllowHeader()
    {
        // Arrange
        var context = new InMemoryHttpContext(InMemoryHttpRequest.Create("POST", "/sample/index"));

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(405, context.MemoryResponse.StatusCode);
        Assert.AreEqual("GET", context.MemoryResponse.Headers["Allow"]);
        Assert.AreEqual(0, _next.Calls);
    }

    [TestMethod]
    [DataRow("/css/site.css")]
    [DataRow("/unknown/action")]
    [DataRow("/sample/doesnotexist")]
    [DataRow("/sample/notanaction")]
    [DataRow("/")]
    public async Task HandleAsync_UnknownRoute_PassesRequestToNextHandler(string path)
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get(path);

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(1, _next.Calls);
        Assert.AreEqual(418, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task HandleAsync_ActionThrows_Returns500WithoutLeakingDetails()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/sample/fail");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(500, context.MemoryResponse.StatusCode);
        Assert.IsFalse(context.MemoryResponse.BodyText.Contains("secret failure details"));
        Assert.AreEqual(1, _logger.Errors.Count);
        Assert.IsInstanceOfType(_logger.Exceptions[0], typeof(InvalidOperationException));
        StringAssert.Contains(_logger.Exceptions[0].Message, "secret failure details");
    }

    [TestMethod]
    public async Task HandleAsync_ActionReturnsNull_Returns500()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/sample/returnsnull");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(500, context.MemoryResponse.StatusCode);
        Assert.AreEqual(1, _logger.Errors.Count);
    }

    [TestMethod]
    public async Task HandleAsync_ActionWithWrongReturnType_Returns500AndLogsContractViolation()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/sample/wrongreturntype");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(500, context.MemoryResponse.StatusCode);
        StringAssert.Contains(_logger.Errors[0], "IHttpResult");
    }

    [TestMethod]
    public async Task HandleAsync_AsyncAction_IsAwaitedAndExecuted()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/sample/async");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual("async", context.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task HandleAsync_BaseController_ReceivesContextOfCurrentRequest()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/sample/whoami");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual("/sample/whoami", context.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task HandleAsync_CancellationTokenParameter_ReceivesRequestToken()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        InMemoryHttpContext context = InMemoryHttpContext.Get("/sample/cancelable");

        // Act
        await CreateHandler().HandleAsync(context, source.Token);

        // Assert
        Assert.AreEqual("True", context.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task HandleAsync_EachRequest_GetsNewControllerInstance()
    {
        // Arrange
        ControllersHandler handler = CreateHandler();
        InMemoryHttpContext first = InMemoryHttpContext.Get("/sample/id");
        InMemoryHttpContext second = InMemoryHttpContext.Get("/sample/id");

        // Act
        await handler.HandleAsync(first);
        await handler.HandleAsync(second);

        // Assert
        Assert.AreNotEqual(first.MemoryResponse.BodyText, second.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task HandleAsync_ParallelRequests_DoNotMixContexts()
    {
        // Arrange
        ControllersHandler handler = CreateHandler();
        var contexts = Enumerable.Range(0, 50).Select(_ => InMemoryHttpContext.Get("/sample/whoami")).ToList();

        // Act
        await Task.WhenAll(contexts.Select(c => Task.Run(() => handler.HandleAsync(c))));

        // Assert
        Assert.IsTrue(contexts.All(c => c.MemoryResponse.BodyText == "/sample/whoami"));
    }

    [TestMethod]
    public async Task HandleAsync_ControllerWithoutBaseController_IsExecuted()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/standalone/ping");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual("pong", context.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task HandleAsync_ControllerDependencies_AreInjectedFromContainer()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/greeting/say?name=Alex");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual("Hello, Alex", context.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task HandleAsync_UnregisteredDependency_Returns500AndLogsError()
    {
        // Arrange
        _services = new ServiceContainer();
        InMemoryHttpContext context = InMemoryHttpContext.Get("/greeting/say?name=Alex");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(500, context.MemoryResponse.StatusCode);
        Assert.AreEqual(1, _logger.Errors.Count);
    }

    [TestMethod]
    public async Task HandleAsync_DisposableController_IsDisposedAfterRequest()
    {
        // Arrange
        int before = DisposableController.DisposeCount;
        InMemoryHttpContext context = InMemoryHttpContext.Get("/disposable/run");

        // Act
        await CreateHandler().HandleAsync(context);

        // Assert
        Assert.AreEqual(before + 1, DisposableController.DisposeCount);
    }

    [TestMethod]
    public async Task HandleAsync_AfterError_HandlerKeepsServingRequests()
    {
        // Arrange
        ControllersHandler handler = CreateHandler();
        InMemoryHttpContext broken = InMemoryHttpContext.Get("/sample/fail");
        InMemoryHttpContext healthy = InMemoryHttpContext.Get("/sample/hello");

        // Act
        await handler.HandleAsync(broken);
        await handler.HandleAsync(healthy);

        // Assert
        Assert.AreEqual(500, broken.MemoryResponse.StatusCode);
        Assert.AreEqual("hello", healthy.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task HandleAsync_CancelledToken_PropagatesCancellation()
    {
        // Arrange
        using var source = new CancellationTokenSource();
        source.Cancel();
        InMemoryHttpContext context = InMemoryHttpContext.Get("/sample/async");

        // Act / Assert
        await AssertEx.ThrowsAsync<OperationCanceledException>(() => CreateHandler().HandleAsync(context, source.Token));
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        // Arrange
        RouteTable routes = RouteTable.FromTypes(Array.Empty<Type>());

        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => new ControllersHandler(null!, _services));
        AssertEx.Throws<ArgumentNullException>(() => new ControllersHandler(routes, null!));
    }
}
