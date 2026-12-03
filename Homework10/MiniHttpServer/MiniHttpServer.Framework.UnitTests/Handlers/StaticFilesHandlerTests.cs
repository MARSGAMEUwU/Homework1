using MiniHttpServer.Framework.Content;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.UnitTests.Fakes;

namespace MiniHttpServer.Framework.UnitTests.Handlers;

/// <summary>Тесты используют временный каталог с «сайтом»; сеть и HttpListener не нужны.</summary>
[TestClass]
public class StaticFilesHandlerTests
{
    private TemporaryDirectory _temp = null!;
    private string _root = string.Empty;
    private ListLogger _logger = null!;
    private RecordingHandler _next = null!;
    private StaticFilesHandler _handler = null!;

    [TestInitialize]
    public void CreateSite()
    {
        _temp = new TemporaryDirectory();
        _root = _temp.Combine("public");

        _temp.WriteFile("outside.txt", "outside the site");
        _temp.WriteFile("public/index.html", "<h1>root</h1>");
        _temp.WriteFile("public/site/index.html", "<h1>site</h1>");
        _temp.WriteFile("public/site/css/style.css", "body{}");
        _temp.WriteFile("public/image.png", new byte[] { 0, 1, 2, 255 });
        _temp.WriteFile("public/data.xyz", "raw");
        _temp.WriteFile("public/.secret", "hidden");
        _temp.WriteFile("public/.git/config", "hidden");
        Directory.CreateDirectory(Path.Combine(_root, "empty-folder"));

        _logger = new ListLogger();
        _next = new RecordingHandler("next", handles: true);
        _handler = new StaticFilesHandler(_root, new MimeTypeProvider(), "index.html", _logger);
        _handler.SetNext(_next);
    }

    [TestCleanup]
    public void DeleteSite() => _temp.Dispose();

    [TestMethod]
    public async Task HandleAsync_ExistingFile_Returns200WithContentHeaders()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/site/css/style.css");

        // Act
        await _handler.HandleAsync(context);

        // Assert
        InMemoryHttpResponse response = context.MemoryResponse;
        Assert.AreEqual(200, response.StatusCode);
        Assert.AreEqual("text/css; charset=utf-8", response.ContentType);
        Assert.AreEqual(6, response.ContentLength64);
        Assert.AreEqual("body{}", response.BodyText);
        Assert.IsTrue(response.Headers.ContainsKey("Last-Modified"));
        Assert.IsTrue(response.IsClosed);
        Assert.AreEqual(0, _next.Calls);
    }

    [TestMethod]
    public async Task HandleAsync_BinaryFile_IsSentByteForByte()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/image.png");

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual("image/png", context.MemoryResponse.ContentType);
        CollectionAssert.AreEqual(new byte[] { 0, 1, 2, 255 }, context.MemoryResponse.BodyBytes);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownExtension_UsesOctetStream()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/data.xyz");

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual("application/octet-stream", context.MemoryResponse.ContentType);
    }

    [TestMethod]
    public async Task HandleAsync_LargeFile_IsStreamedCompletely()
    {
        // Arrange
        byte[] content = new byte[300_000];
        new Random(42).NextBytes(content);
        _temp.WriteFile("public/big.bin", content);
        InMemoryHttpContext context = InMemoryHttpContext.Get("/big.bin");

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual(content.Length, context.MemoryResponse.ContentLength64);
        Assert.IsTrue(content.SequenceEqual(context.MemoryResponse.BodyBytes));
    }

    [TestMethod]
    public async Task HandleAsync_DirectoryWithTrailingSlash_ReturnsIndexHtml()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/site/");

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual(200, context.MemoryResponse.StatusCode);
        Assert.AreEqual("<h1>site</h1>", context.MemoryResponse.BodyText);
        Assert.AreEqual("text/html; charset=utf-8", context.MemoryResponse.ContentType);
    }

    [TestMethod]
    public async Task HandleAsync_RootPath_ReturnsRootIndexHtml()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/");

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual("<h1>root</h1>", context.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task HandleAsync_DirectoryWithoutTrailingSlash_RedirectsToSlashedUrl()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/site");

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual(301, context.MemoryResponse.StatusCode);
        Assert.AreEqual("/site/", context.MemoryResponse.Headers["Location"]);
        Assert.IsTrue(context.MemoryResponse.IsClosed);
    }

    [TestMethod]
    public async Task HandleAsync_RedirectKeepsQueryString()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/site?x=1");

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual("/site/?x=1", context.MemoryResponse.Headers["Location"]);
    }

    [TestMethod]
    public async Task HandleAsync_RedirectIncludesBasePath()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("GET", "/site");
        request.PathBase = "/app";
        var context = new InMemoryHttpContext(request);

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual("/app/site/", context.MemoryResponse.Headers["Location"]);
    }

    [TestMethod]
    public async Task HandleAsync_MissingFile_PassesRequestToNextHandler()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/missing.html");

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual(1, _next.Calls);
        Assert.AreEqual(418, context.MemoryResponse.StatusCode);
    }

    [TestMethod]
    public async Task HandleAsync_DirectoryWithoutIndex_PassesRequestToNextHandler()
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get("/empty-folder/");

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual(1, _next.Calls);
    }

    [TestMethod]
    [DataRow("/../outside.txt")]
    [DataRow("/site/../../outside.txt")]
    [DataRow("/../../../../etc/passwd")]
    public async Task HandleAsync_PathTraversal_IsBlockedAndPassedOn(string path)
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get(path);

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual(1, _next.Calls);
        Assert.IsFalse(context.MemoryResponse.BodyText.Contains("outside the site"));
        Assert.AreEqual(1, _logger.Warnings.Count);
    }

    [TestMethod]
    [DataRow("/.secret")]
    [DataRow("/.git/config")]
    public async Task HandleAsync_HiddenFiles_AreNotServed(string path)
    {
        // Arrange
        InMemoryHttpContext context = InMemoryHttpContext.Get(path);

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual(1, _next.Calls);
        Assert.IsFalse(context.MemoryResponse.BodyText.Contains("hidden"));
    }

    [TestMethod]
    public async Task HandleAsync_PostToExistingFile_IsPassedToNextHandler()
    {
        // Arrange
        var context = new InMemoryHttpContext(InMemoryHttpRequest.Create("POST", "/index.html"));

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual(1, _next.Calls);
    }

    [TestMethod]
    public async Task HandleAsync_HeadRequest_SendsHeadersWithoutBody()
    {
        // Arrange
        var context = new InMemoryHttpContext(InMemoryHttpRequest.Create("HEAD", "/site/css/style.css"));

        // Act
        await _handler.HandleAsync(context);

        // Assert
        Assert.AreEqual(200, context.MemoryResponse.StatusCode);
        Assert.AreEqual(6, context.MemoryResponse.ContentLength64);
        Assert.AreEqual(0, context.MemoryResponse.BodyBytes.Length);
        Assert.IsTrue(context.MemoryResponse.IsClosed);
    }

    [TestMethod]
    public async Task HandleAsync_ServerKeepsWorkingAfterMissingFile()
    {
        // Arrange
        InMemoryHttpContext missing = InMemoryHttpContext.Get("/nope.html");
        InMemoryHttpContext existing = InMemoryHttpContext.Get("/index.html");

        // Act
        await _handler.HandleAsync(missing);
        await _handler.HandleAsync(existing);

        // Assert
        Assert.AreEqual(1, _next.Calls);
        Assert.AreEqual("<h1>root</h1>", existing.MemoryResponse.BodyText);
    }

    [TestMethod]
    public async Task HandleAsync_FileDeletedBetweenRequests_IsTreatedAsMissing()
    {
        // Arrange
        string path = _temp.WriteFile("public/temp.txt", "x");
        File.Delete(path);

        // Act
        await _handler.HandleAsync(InMemoryHttpContext.Get("/temp.txt"));

        // Assert
        Assert.AreEqual(1, _next.Calls);
    }

    [TestMethod]
    public void Constructor_InvalidArguments_Throw()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => new StaticFilesHandler(" ", new MimeTypeProvider()));
        AssertEx.Throws<ArgumentNullException>(() => new StaticFilesHandler(_root, null!));
    }
}
