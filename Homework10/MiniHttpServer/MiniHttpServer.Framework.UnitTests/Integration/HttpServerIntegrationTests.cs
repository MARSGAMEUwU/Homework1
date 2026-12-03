using System.Net;
using System.Net.Sockets;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Content;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.UnitTests.Fakes;

namespace MiniHttpServer.Framework.UnitTests.Integration;

/// <summary>Тесты с настоящим HttpListener на свободном порту loopback.</summary>
[TestClass]
[TestCategory("Integration")]
public class HttpServerIntegrationTests
{
    private TemporaryDirectory _site = null!;
    private HttpClient _client = null!;
    private ListLogger _logger = null!;

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private HttpServer StartServer(out ServerSettings settings, RequestHandler? extra = null)
    {
        settings = new ServerSettings { Host = "127.0.0.1", Port = FreePort(), ShutdownTimeoutSeconds = 2 };

        RequestHandler first = HandlerChain.Create(
            new LoggingHandler(_logger),
            extra ?? new RecordingHandler("pass"),
            new StaticFilesHandler(_site.Path, new MimeTypeProvider(), "index.html", _logger),
            new NotFoundHandler());

        var server = new HttpServer(settings, first, _logger);
        server.Start();
        return server;
    }

    [TestInitialize]
    public void Setup()
    {
        _site = new TemporaryDirectory();
        _site.WriteFile("index.html", "<h1>home</h1>");
        _site.WriteFile("css/site.css", "body{}");
        _logger = new ListLogger();
        _client = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(10) };
    }

    [TestCleanup]
    public void Cleanup()
    {
        _client.Dispose();
        _site.Dispose();
    }

    [TestMethod]
    public async Task Get_Root_ReturnsIndexDocument()
    {
        using HttpServer server = StartServer(out ServerSettings settings);

        HttpResponseMessage response = await _client.GetAsync(settings.Prefix);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("<h1>home</h1>", await response.Content.ReadAsStringAsync());
        Assert.AreEqual("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [TestMethod]
    public async Task Get_StaticCss_ReturnsFileWithCssMime()
    {
        using HttpServer server = StartServer(out ServerSettings settings);

        HttpResponseMessage response = await _client.GetAsync(settings.Prefix + "css/site.css");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/css", response.Content.Headers.ContentType?.MediaType);
    }

    [TestMethod]
    public async Task Get_UnknownPath_Returns404()
    {
        using HttpServer server = StartServer(out ServerSettings settings);

        HttpResponseMessage response = await _client.GetAsync(settings.Prefix + "nope.html");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task Get_HandlerThrows_Returns500AndServerKeepsWorking()
    {
        using HttpServer server = StartServer(out ServerSettings settings, new ThrowingHandler());

        HttpResponseMessage broken = await _client.GetAsync(settings.Prefix + "boom");
        HttpResponseMessage healthy = await _client.GetAsync(settings.Prefix);

        Assert.AreEqual(HttpStatusCode.InternalServerError, broken.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, healthy.StatusCode);
        Assert.IsTrue(server.IsRunning);
    }

    [TestMethod]
    public async Task Get_ManyParallelRequests_AllSucceed()
    {
        using HttpServer server = StartServer(out ServerSettings settings);

        HttpResponseMessage[] responses = await Task.WhenAll(
            Enumerable.Range(0, 60).Select(_ => _client.GetAsync(settings.Prefix)));

        Assert.IsTrue(responses.All(r => r.StatusCode == HttpStatusCode.OK));
    }

    [TestMethod]
    public async Task Get_PathTraversal_DoesNotLeakFilesOutsideRoot()
    {
        using HttpServer server = StartServer(out ServerSettings settings);

        HttpResponseMessage response = await _client.GetAsync(settings.Prefix + "..%2f..%2fetc/passwd");

        Assert.AreNotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task Response_ContainsHardeningHeaders()
    {
        using HttpServer server = StartServer(out ServerSettings settings);

        HttpResponseMessage response = await _client.GetAsync(settings.Prefix);

        Assert.IsTrue(response.Headers.Contains("X-Content-Type-Options"));
    }

    [TestMethod]
    public void Start_Twice_ThrowsInvalidOperationException()
    {
        using HttpServer server = StartServer(out _);

        AssertEx.Throws<InvalidOperationException>(() => server.Start());
    }

    [TestMethod]
    public void Start_PortAlreadyInUse_Throws()
    {
        using HttpServer first = StartServer(out ServerSettings settings);
        var second = new HttpServer(settings, new NotFoundHandler(), _logger);

        try
        {
            AssertEx.Throws<HttpListenerException>(() => second.Start());
            Assert.IsFalse(second.IsRunning);
        }
        finally
        {
            second.Dispose();
        }
    }

    [TestMethod]
    public void Start_InvalidSettings_ThrowsInvalidOperationException()
    {
        var server = new HttpServer(new ServerSettings { Port = 0 }, new NotFoundHandler());

        AssertEx.Throws<InvalidOperationException>(() => server.Start());
        Assert.IsFalse(server.IsRunning);
    }

    [TestMethod]
    public async Task Stop_ReleasesPortAndIsIdempotent()
    {
        HttpServer server = StartServer(out ServerSettings settings);

        server.Stop();
        server.Stop();

        Assert.IsFalse(server.IsRunning);
        await AssertEx.ThrowsAsync<HttpRequestException>(() => _client.GetAsync(settings.Prefix));

        var again = new HttpServer(settings, new NotFoundHandler(), _logger);
        again.Start();
        Assert.IsTrue(again.IsRunning);
        again.Dispose();
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        AssertEx.Throws<ArgumentNullException>(() => new HttpServer(null!, new NotFoundHandler()));
        AssertEx.Throws<ArgumentNullException>(() => new HttpServer(new ServerSettings(), null!));
    }
}
