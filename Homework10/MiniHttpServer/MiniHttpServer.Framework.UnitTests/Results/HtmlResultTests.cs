using System.Text;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.UnitTests.Results;

[TestClass]
public class HtmlResultTests
{
    [TestMethod]
    public async Task ExecuteAsync_Html_WritesBodyWithHtmlContentType()
    {
        // Arrange
        var response = new InMemoryHttpResponse();
        IHttpResult result = new HtmlResult("<h1>Hello</h1>");

        // Act
        await result.ExecuteAsync(response);

        // Assert
        Assert.AreEqual(200, response.StatusCode);
        Assert.AreEqual("text/html; charset=utf-8", response.ContentType);
        Assert.AreEqual("<h1>Hello</h1>", response.BodyText);
    }

    [TestMethod]
    public async Task ExecuteAsync_CyrillicHtml_ContentLengthEqualsUtf8ByteCount()
    {
        // Arrange
        var response = new InMemoryHttpResponse();
        string html = "<p>Привет, мир!</p>";

        // Act
        await new HtmlResult(html).ExecuteAsync(response);

        // Assert
        Assert.AreEqual(Encoding.UTF8.GetByteCount(html), response.ContentLength64);
        Assert.AreEqual(html, response.BodyText);
    }

    [TestMethod]
    public async Task ExecuteAsync_CustomStatusCode_IsApplied()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new HtmlResult("<p>nope</p>", 404).ExecuteAsync(response);

        // Assert
        Assert.AreEqual(404, response.StatusCode);
    }

    [TestMethod]
    public async Task ExecuteAsync_EmptyHtml_SendsEmptyBodyWithZeroLength()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new HtmlResult(string.Empty).ExecuteAsync(response);

        // Assert
        Assert.AreEqual(0, response.ContentLength64);
        Assert.AreEqual(0, response.BodyBytes.Length);
    }

    [TestMethod]
    public async Task ExecuteAsync_Result_DoesNotCloseResponse()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new HtmlResult("x").ExecuteAsync(response);

        // Assert
        Assert.IsFalse(response.IsClosed);
    }

    [TestMethod]
    public async Task ExecuteAsync_ClosedResponse_ThrowsInvalidOperationException()
    {
        // Arrange
        var response = new InMemoryHttpResponse();
        response.Close();

        // Act / Assert
        await AssertEx.ThrowsAsync<InvalidOperationException>(() => new HtmlResult("x").ExecuteAsync(response));
        Assert.AreEqual(0, response.BodyBytes.Length);
    }

    [TestMethod]
    public void Constructor_NullHtml_ThrowsArgumentNullException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => new HtmlResult(null!));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(99)]
    [DataRow(600)]
    public void Constructor_InvalidStatusCode_ThrowsArgumentOutOfRangeException(int status)
    {
        // Act / Assert
        AssertEx.Throws<ArgumentOutOfRangeException>(() => new HtmlResult("x", status));
    }
}
