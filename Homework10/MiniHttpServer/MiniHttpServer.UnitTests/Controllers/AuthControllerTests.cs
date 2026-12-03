using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Services;
using MiniHttpServer.UnitTests.Fakes;

namespace MiniHttpServer.UnitTests.Controllers;

[TestClass]
public class AuthControllerTests
{
    private FakeEmailService _email = null!;
    private ListLogger _logger = null!;
    private AuthController _controller = null!;

    [TestInitialize]
    public void Setup()
    {
        _email = new FakeEmailService();
        _logger = new ListLogger();
        _controller = new AuthController(_email, _logger);
        _controller.Initialize(InMemoryHttpContext.PostForm("/auth/sendemail", "x=1"));
    }

    private static async Task<InMemoryHttpResponse> Run(IHttpResult result)
    {
        var response = new InMemoryHttpResponse();
        await result.ExecuteAsync(response);
        return response;
    }

    [TestMethod]
    public async Task SendEmail_ValidInput_SendsEmailAndReturnsSuccess()
    {
        // Act
        InMemoryHttpResponse response = await Run(await _controller.SendEmail("alex", "Привет", CancellationToken.None));

        // Assert
        Assert.AreEqual(200, response.StatusCode);
        StringAssert.Contains(response.BodyText, "\"success\":true");
        Assert.AreEqual(1, _email.Sent.Count);
        StringAssert.Contains(_email.Sent[0].Subject, "alex");
        StringAssert.Contains(_email.Sent[0].Body, "Привет");
    }

    [TestMethod]
    [DataRow("", "text")]
    [DataRow("  ", "text")]
    [DataRow("user", "")]
    [DataRow("user", "   ")]
    public async Task SendEmail_EmptyField_Returns400AndDoesNotSend(string user, string message)
    {
        // Act
        InMemoryHttpResponse response = await Run(await _controller.SendEmail(user, message, CancellationToken.None));

        // Assert
        Assert.AreEqual(400, response.StatusCode);
        StringAssert.Contains(response.BodyText, "\"success\":false");
        Assert.AreEqual(0, _email.Sent.Count);
    }

    [TestMethod]
    public async Task SendEmail_TooLongUserName_Returns400()
    {
        // Act
        InMemoryHttpResponse response = await Run(
            await _controller.SendEmail(new string('a', AuthController.MaxUserNameLength + 1), "m", CancellationToken.None));

        // Assert
        Assert.AreEqual(400, response.StatusCode);
        Assert.AreEqual(0, _email.Sent.Count);
    }

    [TestMethod]
    public async Task SendEmail_TooLongMessage_Returns400()
    {
        // Act
        InMemoryHttpResponse response = await Run(
            await _controller.SendEmail("u", new string('a', AuthController.MaxMessageLength + 1), CancellationToken.None));

        // Assert
        Assert.AreEqual(400, response.StatusCode);
    }

    [TestMethod]
    public async Task SendEmail_MaxLengthValues_AreAccepted()
    {
        // Act
        InMemoryHttpResponse response = await Run(await _controller.SendEmail(
            new string('a', AuthController.MaxUserNameLength),
            new string('b', AuthController.MaxMessageLength),
            CancellationToken.None));

        // Assert
        Assert.AreEqual(200, response.StatusCode);
    }

    [TestMethod]
    public async Task SendEmail_ServiceFails_Returns502WithoutLeakingDetails()
    {
        // Arrange
        _email.ToThrow = new EmailSendException("smtp down", new InvalidOperationException("password=secret"));

        // Act
        InMemoryHttpResponse response = await Run(await _controller.SendEmail("u", "m", CancellationToken.None));

        // Assert
        Assert.AreEqual(502, response.StatusCode);
        Assert.IsFalse(response.BodyText.Contains("secret"));
        Assert.IsFalse(response.BodyText.Contains("smtp down"));
        Assert.AreEqual(1, _logger.Errors.Count);
    }

    [TestMethod]
    public async Task SendEmail_Cancelled_PropagatesCancellation()
    {
        // Arrange
        _email.ToThrow = new OperationCanceledException();

        // Act / Assert
        await AssertEx.ThrowsAsync<OperationCanceledException>(() => _controller.SendEmail("u", "m", CancellationToken.None));
    }

    [TestMethod]
    public void Constructor_NullDependencies_Throw()
    {
        AssertEx.Throws<ArgumentNullException>(() => new AuthController(null!, _logger));
        AssertEx.Throws<ArgumentNullException>(() => new AuthController(_email, null!));
    }
}
