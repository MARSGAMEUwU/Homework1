using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.UnitTests.Fakes;

namespace MiniHttpServer.Framework.UnitTests.Handlers;

[TestClass]
public class RequestHandlerTests
{
    [TestMethod]
    public async Task HandleAsync_HandlerPassesRequest_NextHandlerIsCalledInOrder()
    {
        // Arrange
        var log = new List<string>();
        var first = new RecordingHandler("first", log);
        var second = new RecordingHandler("second", log);
        var third = new RecordingHandler("third", log, handles: true);
        RequestHandler head = HandlerChain.Create(first, second, third);
        InMemoryHttpContext context = InMemoryHttpContext.Get("/");

        // Act
        await head.HandleAsync(context);

        // Assert
        CollectionAssert.AreEqual(new[] { "first", "second", "third" }, log);
        Assert.AreEqual(418, context.MemoryResponse.StatusCode);
        Assert.IsTrue(context.MemoryResponse.IsClosed);
    }

    [TestMethod]
    public async Task HandleAsync_HandlerCompletesRequest_NextHandlerIsNotCalled()
    {
        // Arrange
        var log = new List<string>();
        var first = new RecordingHandler("first", log, handles: true);
        var second = new RecordingHandler("second", log);
        RequestHandler head = HandlerChain.Create(first, second);

        // Act
        await head.HandleAsync(InMemoryHttpContext.Get("/"));

        // Assert
        CollectionAssert.AreEqual(new[] { "first" }, log);
        Assert.AreEqual(0, second.Calls);
    }

    [TestMethod]
    public async Task HandleAsync_LastHandlerPassesRequest_CompletesWithoutErrorAndResponseStaysOpen()
    {
        // Arrange
        var last = new RecordingHandler("last");
        InMemoryHttpContext context = InMemoryHttpContext.Get("/");

        // Act
        await last.HandleAsync(context);

        // Assert
        Assert.IsFalse(context.MemoryResponse.IsClosed);
    }

    [TestMethod]
    public async Task HandleAsync_ChainCanBeReused_ForManyRequests()
    {
        // Arrange
        var log = new List<string>();
        RequestHandler head = HandlerChain.Create(new RecordingHandler("a", log), new RecordingHandler("b", log, handles: true));

        // Act
        await head.HandleAsync(InMemoryHttpContext.Get("/1"));
        await head.HandleAsync(InMemoryHttpContext.Get("/2"));

        // Assert
        CollectionAssert.AreEqual(new[] { "a", "b", "a", "b" }, log);
    }

    [TestMethod]
    public void SetNext_ReturnsNextHandler_ForFluentChaining()
    {
        // Arrange
        var a = new RecordingHandler("a");
        var b = new RecordingHandler("b");

        // Act
        RequestHandler returned = a.SetNext(b);

        // Assert
        Assert.AreSame(b, returned);
    }

    [TestMethod]
    public void SetNext_SameHandler_ThrowsArgumentException()
    {
        // Arrange
        var a = new RecordingHandler("a");

        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => a.SetNext(a));
    }

    [TestMethod]
    public void SetNext_Null_ThrowsArgumentNullException()
    {
        // Arrange
        var a = new RecordingHandler("a");

        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => a.SetNext(null!));
    }

    [TestMethod]
    public void HandlerChain_Create_WithoutHandlers_ThrowsArgumentException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => HandlerChain.Create());
    }

    [TestMethod]
    public void HandlerChain_Create_ReturnsFirstHandler()
    {
        // Arrange
        var a = new RecordingHandler("a");
        var b = new RecordingHandler("b");

        // Act
        RequestHandler head = HandlerChain.Create(a, b);

        // Assert
        Assert.AreSame(a, head);
    }
}
