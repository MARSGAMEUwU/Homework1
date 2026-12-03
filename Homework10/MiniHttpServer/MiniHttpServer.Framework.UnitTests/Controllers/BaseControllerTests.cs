using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.UnitTests.Fakes;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.UnitTests.Controllers;

[TestClass]
public class BaseControllerTests
{
    private static ProbeController Initialized(IServiceProvider? services = null)
    {
        var controller = new ProbeController();
        controller.Initialize(InMemoryHttpContext.Get("/probe"), services);
        return controller;
    }

    [TestMethod]
    public void Context_BeforeInitialize_ThrowsInvalidOperationException()
    {
        // Arrange
        var controller = new ProbeController();

        // Act / Assert
        AssertEx.Throws<InvalidOperationException>(() => _ = controller.CurrentContext);
    }

    [TestMethod]
    public void Initialize_SetsContextForCurrentRequest()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/probe");
        var controller = new ProbeController();

        // Act
        controller.Initialize(context);

        // Assert
        Assert.AreSame(context, controller.CurrentContext);
    }

    [TestMethod]
    public void Initialize_Twice_ThrowsInvalidOperationException()
    {
        // Arrange
        ProbeController controller = Initialized();

        // Act / Assert
        AssertEx.Throws<InvalidOperationException>(() => controller.Initialize(InMemoryHttpContext.Get("/other")));
    }

    [TestMethod]
    public void Initialize_Null_ThrowsArgumentNullException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => new ProbeController().Initialize(null!));
    }

    [TestMethod]
    public void Contexts_OfDifferentControllers_AreIndependent()
    {
        // Arrange
        InMemoryHttpContext first = InMemoryHttpContext.Get("/a");
        InMemoryHttpContext second = InMemoryHttpContext.Get("/b");
        var controllerA = new ProbeController();
        var controllerB = new ProbeController();

        // Act
        controllerA.Initialize(first);
        controllerB.Initialize(second);

        // Assert
        Assert.AreSame(first, controllerA.CurrentContext);
        Assert.AreSame(second, controllerB.CurrentContext);
    }

    [TestMethod]
    public void Services_WithoutContainer_ReturnsEmptyProvider()
    {
        // Arrange
        ProbeController controller = Initialized();

        // Act
        object? service = controller.CurrentServices.GetService(typeof(string));

        // Assert
        Assert.IsNull(service);
    }

    [TestMethod]
    public async Task Html_ReturnsHtmlResultWithGivenStatus()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        IHttpResult result = Initialized().CallHtml("<p>x</p>", 201);
        await result.ExecuteAsync(response);

        // Assert
        Assert.IsInstanceOfType(result, typeof(HtmlResult));
        Assert.AreEqual(201, response.StatusCode);
        Assert.AreEqual("<p>x</p>", response.BodyText);
    }

    [TestMethod]
    public async Task Json_ReturnsJsonResult()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        IHttpResult result = Initialized().CallJson(new { ok = true });
        await result.ExecuteAsync(response);

        // Assert
        Assert.IsInstanceOfType(result, typeof(JsonResult));
        Assert.AreEqual("{\"ok\":true}", response.BodyText);
    }

    [TestMethod]
    public async Task Text_ReturnsTextResult()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        IHttpResult result = Initialized().CallText("hi", 202);
        await result.ExecuteAsync(response);

        // Assert
        Assert.IsInstanceOfType(result, typeof(TextResult));
        Assert.AreEqual(202, response.StatusCode);
    }

    [TestMethod]
    public async Task Redirect_ReturnsRedirectResult()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        IHttpResult result = Initialized().CallRedirect("/home", permanent: true);
        await result.ExecuteAsync(response);

        // Assert
        Assert.IsInstanceOfType(result, typeof(RedirectResult));
        Assert.AreEqual(301, response.StatusCode);
    }

    [TestMethod]
    public void Page_WithConfiguredServices_UsesRendererAndTemplatesDirectory()
    {
        // Arrange
        using var temp = new TemporaryDirectory();
        var settings = new ServerSettings { TemplatesDirectoryPath = temp.Path };
        var renderer = new FakeRenderer();
        IServiceProvider services = new ServiceContainer()
            .AddSingleton(settings)
            .AddSingleton<IHtmlTemplateRenderer>(renderer);
        var model = new { Name = "Alex" };

        // Act
        IHttpResult result = Initialized(services).CallPage("User/Profile.html", model, 200);

        // Assert
        var page = (PageResult)result;
        Assert.AreEqual(Path.GetFullPath(Path.Combine(temp.Path, "User", "Profile.html")), page.TemplatePath);
        Assert.AreSame(model, page.Model);
    }

    [TestMethod]
    public async Task Page_Executed_RendersThroughRegisteredRenderer()
    {
        // Arrange
        using var temp = new TemporaryDirectory();
        var renderer = new FakeRenderer { Html = "<p>from fake</p>" };
        IServiceProvider services = new ServiceContainer()
            .AddSingleton(new ServerSettings { TemplatesDirectoryPath = temp.Path })
            .AddSingleton<IHtmlTemplateRenderer>(renderer);
        var response = new InMemoryHttpResponse();

        // Act
        await Initialized(services).CallPage("a.html", new { }).ExecuteAsync(response);

        // Assert
        Assert.AreEqual("<p>from fake</p>", response.BodyText);
        Assert.AreEqual(1, renderer.Calls);
    }

    [TestMethod]
    [DataRow("../secret.html")]
    [DataRow("/../../etc/passwd")]
    public void Page_PathOutsideTemplatesDirectory_ThrowsArgumentException(string template)
    {
        // Arrange
        using var temp = new TemporaryDirectory();
        IServiceProvider services = new ServiceContainer()
            .AddSingleton(new ServerSettings { TemplatesDirectoryPath = temp.Combine("templates") });
        ProbeController controller = Initialized(services);

        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => controller.CallPage(template, new { }));
    }

    [TestMethod]
    public void Page_WithoutServices_StillReturnsPageResult()
    {
        // Act
        IHttpResult result = Initialized().CallPage("User/Profile.html", new { });

        // Assert
        Assert.IsInstanceOfType(result, typeof(PageResult));
    }

    [TestMethod]
    public void Page_InvalidArguments_Throw()
    {
        // Arrange
        ProbeController controller = Initialized();

        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => controller.CallPage(" ", new { }));
        AssertEx.Throws<ArgumentNullException>(() => controller.CallPage("a.html", null!));
    }
}
