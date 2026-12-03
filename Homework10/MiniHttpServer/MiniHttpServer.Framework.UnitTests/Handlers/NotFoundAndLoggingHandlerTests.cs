using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.UnitTests.Fakes;

namespace MiniHttpServer.Framework.UnitTests.Handlers;

[TestClass]
public class NotFoundHandlerTests
{
    [TestMethod]
    public async Task HandleAsync_AnyRequest_Returns404HtmlAndClosesResponse()
    {
        // Arrange
        var handler = new NotFoundHandler();
        InMemoryHttpContext context = InMemoryHttpContext.Get("/missing");

        // Act
        await handler.HandleAsync(context);

        // Assert
        InMemoryHttpResponse response = context.MemoryResponse;
        Assert.AreEqual(404, response.StatusCode);
        Assert.AreEqual("text/html; charset=utf-8", response.ContentType);
        StringAssert.Contains(response.BodyText, "404");
        Assert.AreEqual(response.BodyBytes.Length, response.ContentLength64);
        Assert.IsTrue(response.IsClosed);
    }

    [TestMethod]
    public async Task HandleAsync_NextHandlerConfigured_IsNeverCalled()
    {
        // Arrange
        var next = new RecordingHandler("next");
        var handler = new NotFoundHandler();
        handler.SetNext(next);

        // Act
        await handler.HandleAsync(InMemoryHttpContext.Get("/x"));

        // Assert
        Assert.AreEqual(0, next.Calls);
    }

    [TestMethod]
    public async Task HandleAsync_RequestPath_IsNotReflectedInBody()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/<script>alert(1)</script>");

        // Act
        await new NotFoundHandler().HandleAsync(context);

        // Assert
        Assert.IsFalse(context.MemoryResponse.BodyText.Contains("alert(1)"));
    }
}

[TestClass]
public class LoggingHandlerTests
{
    [TestMethod]
    public async Task HandleAsync_Request_LogsMethodAndUrl()
    {
        // Arrange
        var logger = new ListLogger();
        var handler = new LoggingHandler(logger);
        InMemoryHttpContext context = InMemoryHttpContext.Get("/test/details?id=1");

        // Act
        await handler.HandleAsync(context);

        // Assert
        Assert.AreEqual(1, logger.Infos.Count);
        StringAssert.Contains(logger.Infos[0], "GET");
        StringAssert.Contains(logger.Infos[0], "/test/details?id=1");
    }

    [TestMethod]
    public async Task HandleAsync_Request_IsPassedToNextHandlerWithoutChangingResponse()
    {
        // Arrange
        var next = new RecordingHandler("next");
        var handler = new LoggingHandler(new ListLogger());
        handler.SetNext(next);
        InMemoryHttpContext context = InMemoryHttpContext.Get("/x");

        // Act
        await handler.HandleAsync(context);

        // Assert
        Assert.AreEqual(1, next.Calls);
        Assert.IsFalse(context.MemoryResponse.IsClosed);
        Assert.AreEqual(200, context.MemoryResponse.StatusCode);
        Assert.AreEqual(0, context.MemoryResponse.BodyBytes.Length);
    }

    [TestMethod]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => new LoggingHandler(null!));
    }
}
