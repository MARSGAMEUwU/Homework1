using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Routing;

namespace MiniHttpServer.Framework.UnitTests.Routing;

[TestClass]
public class RequestParameterReaderTests
{
    private const long Limit = 1024;

    [TestMethod]
    public async Task ReadAsync_GetRequest_ReturnsQueryValues()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("GET", "/x?id=15&name=Alex");

        // Act
        ParameterReadResult result = await RequestParameterReader.ReadAsync(request, Limit);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual("15", result.Values["id"]);
        Assert.AreEqual("Alex", result.Values["name"]);
    }

    [TestMethod]
    public async Task ReadAsync_PostForm_ReturnsBodyValues()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("POST", "/x");
        request.SetBody("demoUser=Alex&message=Hello+World", "application/x-www-form-urlencoded");

        // Act
        ParameterReadResult result = await RequestParameterReader.ReadAsync(request, Limit);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual("Alex", result.Values["demoUser"]);
        Assert.AreEqual("Hello World", result.Values["message"]);
    }

    [TestMethod]
    public async Task ReadAsync_ContentTypeWithCharset_IsAccepted()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("POST", "/x");
        request.SetBody("a=1", "application/x-www-form-urlencoded; charset=UTF-8");

        // Act
        ParameterReadResult result = await RequestParameterReader.ReadAsync(request, Limit);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual("1", result.Values["a"]);
    }

    [TestMethod]
    public async Task ReadAsync_CyrillicBody_IsDecodedCorrectly()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("POST", "/x");
        request.SetBody("message=%D0%9F%D1%80%D0%B8%D0%B2%D0%B5%D1%82", "application/x-www-form-urlencoded");

        // Act
        ParameterReadResult result = await RequestParameterReader.ReadAsync(request, Limit);

        // Assert
        Assert.AreEqual("Привет", result.Values["message"]);
    }

    [TestMethod]
    public async Task ReadAsync_NameInBodyAndQuery_BodyWins()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("POST", "/x?name=query&only=q");
        request.SetBody("name=body", "application/x-www-form-urlencoded");

        // Act
        ParameterReadResult result = await RequestParameterReader.ReadAsync(request, Limit);

        // Assert
        Assert.AreEqual("body", result.Values["name"]);
        Assert.AreEqual("q", result.Values["only"]);
    }

    [TestMethod]
    public async Task ReadAsync_PostWithoutBody_Succeeds()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("POST", "/x?a=1");

        // Act
        ParameterReadResult result = await RequestParameterReader.ReadAsync(request, Limit);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual("1", result.Values["a"]);
    }

    [TestMethod]
    public async Task ReadAsync_UnsupportedContentType_Returns415()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("POST", "/x");
        request.SetBody("{\"a\":1}", "application/json");

        // Act
        ParameterReadResult result = await RequestParameterReader.ReadAsync(request, Limit);

        // Assert
        Assert.IsFalse(result.Success);
        Assert.AreEqual(415, result.ErrorStatusCode);
    }

    [TestMethod]
    public async Task ReadAsync_DeclaredLengthAboveLimit_Returns413()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("POST", "/x");
        request.SetBody("a=1", "application/x-www-form-urlencoded");
        request.DeclareContentLength(Limit + 1);

        // Act
        ParameterReadResult result = await RequestParameterReader.ReadAsync(request, Limit);

        // Assert
        Assert.AreEqual(413, result.ErrorStatusCode);
    }

    [TestMethod]
    public async Task ReadAsync_UnknownLengthButBodyAboveLimit_Returns413()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("POST", "/x");
        request.SetBody("a=" + new string('x', 5000), "application/x-www-form-urlencoded");
        request.DeclareContentLength(-1);

        // Act
        ParameterReadResult result = await RequestParameterReader.ReadAsync(request, Limit);

        // Assert
        Assert.AreEqual(413, result.ErrorStatusCode);
    }

    [TestMethod]
    public async Task ReadAsync_BodyExactlyAtLimit_IsAccepted()
    {
        // Arrange
        string body = "a=" + new string('x', (int)Limit - 2);
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("POST", "/x");
        request.SetBody(body, "application/x-www-form-urlencoded");

        // Act
        ParameterReadResult result = await RequestParameterReader.ReadAsync(request, Limit);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual((int)Limit - 2, result.Values["a"].Length);
    }

    [TestMethod]
    public async Task ReadAsync_GetRequestWithBody_IgnoresBody()
    {
        // Arrange
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("GET", "/x?a=1");
        request.SetBody("b=2", "application/x-www-form-urlencoded");

        // Act
        ParameterReadResult result = await RequestParameterReader.ReadAsync(request, Limit);

        // Assert
        Assert.IsFalse(result.Values.ContainsKey("b"));
    }
}
