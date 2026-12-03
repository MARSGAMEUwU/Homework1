using System.Text.Json;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.UnitTests.Results;

[TestClass]
public class JsonResultTests
{
    [TestMethod]
    public async Task ExecuteAsync_AnonymousObject_WritesJsonWithJsonContentType()
    {
        // Arrange
        var response = new InMemoryHttpResponse();
        IHttpResult result = new JsonResult(new { Id = 15, Name = "Alex", IsActive = true });

        // Act
        await result.ExecuteAsync(response);

        // Assert
        Assert.AreEqual(200, response.StatusCode);
        Assert.AreEqual("application/json; charset=utf-8", response.ContentType);
        Assert.AreEqual("{\"Id\":15,\"Name\":\"Alex\",\"IsActive\":true}", response.BodyText);
    }

    [TestMethod]
    public async Task ExecuteAsync_ContentLength_EqualsBodySize()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new JsonResult(new { text = "Привет" }).ExecuteAsync(response);

        // Assert
        Assert.AreEqual(response.BodyBytes.Length, response.ContentLength64);
    }

    [TestMethod]
    public async Task ExecuteAsync_Cyrillic_IsNotEscaped()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new JsonResult(new { message = "Сообщение отправлено" }).ExecuteAsync(response);

        // Assert
        StringAssert.Contains(response.BodyText, "Сообщение отправлено");
    }

    [TestMethod]
    public async Task ExecuteAsync_HtmlSensitiveCharacters_AreEscaped()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new JsonResult(new { text = "<script>" }).ExecuteAsync(response);

        // Assert
        Assert.IsFalse(response.BodyText.Contains('<'));
        using JsonDocument document = JsonDocument.Parse(response.BodyText);
        Assert.AreEqual("<script>", document.RootElement.GetProperty("text").GetString());
    }

    [TestMethod]
    public async Task ExecuteAsync_CustomStatus_IsApplied()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new JsonResult(new { success = false }, 400).ExecuteAsync(response);

        // Assert
        Assert.AreEqual(400, response.StatusCode);
    }

    [TestMethod]
    public async Task ExecuteAsync_CustomOptions_AreUsed()
    {
        // Arrange
        var response = new InMemoryHttpResponse();
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        // Act
        await new JsonResult(new { UserName = "x" }, 200, options).ExecuteAsync(response);

        // Assert
        Assert.AreEqual("{\"userName\":\"x\"}", response.BodyText);
    }

    [TestMethod]
    public async Task ExecuteAsync_Collection_IsSerializedAsArray()
    {
        // Arrange
        var response = new InMemoryHttpResponse();

        // Act
        await new JsonResult(new[] { 1, 2, 3 }).ExecuteAsync(response);

        // Assert
        Assert.AreEqual("[1,2,3]", response.BodyText);
    }

    [TestMethod]
    public async Task ExecuteAsync_ClosedResponse_ThrowsInvalidOperationException()
    {
        // Arrange
        var response = new InMemoryHttpResponse();
        response.Close();

        // Act / Assert
        await AssertEx.ThrowsAsync<InvalidOperationException>(() => new JsonResult(new { a = 1 }).ExecuteAsync(response));
    }

    [TestMethod]
    public void Constructor_NullData_ThrowsArgumentNullException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => new JsonResult(null!));
    }
}
