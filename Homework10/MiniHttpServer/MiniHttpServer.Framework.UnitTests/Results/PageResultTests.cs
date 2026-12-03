using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.UnitTests.Fakes;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.UnitTests.Results;

[TestClass]
public class PageResultTests
{
    [TestMethod]
    public async Task ExecuteAsync_ValidTemplate_PassesPathAndModelToRenderer()
    {
        // Arrange
        var renderer = new FakeRenderer { Html = "<h1>Alex</h1>" };
        var model = new { Name = "Alex" };
        var response = new InMemoryHttpResponse();
        IHttpResult result = new PageResult("/templates/User/Profile.html", model, renderer);

        // Act
        await result.ExecuteAsync(response);

        // Assert
        Assert.AreEqual(1, renderer.Calls);
        Assert.AreEqual("/templates/User/Profile.html", renderer.LastFilePath);
        Assert.AreSame(model, renderer.LastModel);
    }

    [TestMethod]
    public async Task ExecuteAsync_RenderedHtml_IsSentAsHtmlResponse()
    {
        // Arrange
        var renderer = new FakeRenderer { Html = "<h1>Привет</h1>" };
        var response = new InMemoryHttpResponse();

        // Act
        await new PageResult("t.html", new { }, renderer).ExecuteAsync(response);

        // Assert
        Assert.AreEqual(200, response.StatusCode);
        Assert.AreEqual("text/html; charset=utf-8", response.ContentType);
        Assert.AreEqual("<h1>Привет</h1>", response.BodyText);
        Assert.AreEqual(response.BodyBytes.Length, response.ContentLength64);
    }

    [TestMethod]
    public async Task ExecuteAsync_CustomStatus_IsApplied()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new PageResult("t.html", new { }, new FakeRenderer(), 404).ExecuteAsync(response);

        // Assert
        Assert.AreEqual(404, response.StatusCode);
    }

    [TestMethod]
    public async Task ExecuteAsync_RendererFails_ExceptionPropagatesAndNothingIsWritten()
    {
        // Arrange
        var renderer = new FakeRenderer { ExceptionToThrow = new TemplateRenderException("нет свойства", 3) };
        var response = new InMemoryHttpResponse();

        // Act
        await AssertEx.ThrowsAsync<TemplateRenderException>(() => new PageResult("t.html", new { }, renderer).ExecuteAsync(response));

        // Assert
        Assert.AreEqual(0, response.BodyBytes.Length);
        Assert.IsFalse(response.IsClosed);
    }

    [TestMethod]
    public void Constructor_InvalidArguments_Throw()
    {
        // Arrange
        var renderer = new FakeRenderer();

        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => new PageResult(" ", new { }, renderer));
        AssertEx.Throws<ArgumentNullException>(() => new PageResult("t.html", null!, renderer));
        AssertEx.Throws<ArgumentNullException>(() => new PageResult("t.html", new { }, null!));
    }

    [TestMethod]
    public void Properties_ReflectConstructorArguments()
    {
        // Arrange
        var model = new { A = 1 };

        // Act
        var result = new PageResult("x/y.html", model, new FakeRenderer(), 201);

        // Assert
        Assert.AreEqual("x/y.html", result.TemplatePath);
        Assert.AreSame(model, result.Model);
        Assert.AreEqual(201, result.StatusCode);
    }
}
