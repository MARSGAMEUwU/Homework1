using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.UnitTests.Results;

[TestClass]
public class TextResultTests
{
    [TestMethod]
    public async Task ExecuteAsync_Text_WritesPlainTextBody()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new TextResult("Hello World!").ExecuteAsync(response);

        // Assert
        Assert.AreEqual(200, response.StatusCode);
        Assert.AreEqual("text/plain; charset=utf-8", response.ContentType);
        Assert.AreEqual("Hello World!", response.BodyText);
        Assert.AreEqual(12, response.ContentLength64);
    }

    [TestMethod]
    public async Task ExecuteAsync_CustomStatusAndContentType_AreApplied()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new TextResult("a,b", 201, "text/csv; charset=utf-8").ExecuteAsync(response);

        // Assert
        Assert.AreEqual(201, response.StatusCode);
        Assert.AreEqual("text/csv; charset=utf-8", response.ContentType);
    }

    [TestMethod]
    public void Constructor_NullText_ThrowsArgumentNullException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => new TextResult(null!));
    }
}

[TestClass]
public class RedirectResultTests
{
    [TestMethod]
    public async Task ExecuteAsync_Temporary_Sends302WithLocation()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new RedirectResult("/login").ExecuteAsync(response);

        // Assert
        Assert.AreEqual(302, response.StatusCode);
        Assert.AreEqual("/login", response.Headers["Location"]);
        Assert.AreEqual(0, response.ContentLength64);
        Assert.AreEqual(0, response.BodyBytes.Length);
    }

    [TestMethod]
    public async Task ExecuteAsync_Permanent_Sends301()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new RedirectResult("/new", permanent: true).ExecuteAsync(response);

        // Assert
        Assert.AreEqual(301, response.StatusCode);
    }

    [TestMethod]
    public void Constructor_LocationWithLineBreak_ThrowsArgumentException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => new RedirectResult("/a\r\nSet-Cookie: x=y"));
    }

    [TestMethod]
    public void Constructor_EmptyLocation_ThrowsArgumentException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => new RedirectResult(" "));
    }
}
