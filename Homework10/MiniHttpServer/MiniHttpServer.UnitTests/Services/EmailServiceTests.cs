using MiniHttpServer.Services;
using MiniHttpServer.UnitTests.Fakes;

namespace MiniHttpServer.UnitTests.Services;

[TestClass]
public class EmailServiceTests
{
    private RecordingTransport _transport = null!;
    private ListLogger _logger = null!;
    private EmailService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        _transport = new RecordingTransport();
        _logger = new ListLogger();
        _service = new EmailService(
            new EmailSettings { FromAddress = "from@test.local", ToAddress = "default@test.local" },
            _transport,
            _logger);
    }

    [TestMethod]
    public async Task SendAsync_NoRecipient_UsesAddressFromSettings()
    {
        await _service.SendAsync(new EmailMessage("Тема", "Текст"));

        Assert.AreEqual(1, _transport.Messages.Count);
        Assert.AreEqual("from@test.local", _transport.Messages[0].From);
        Assert.AreEqual("default@test.local", _transport.Messages[0].To);
        Assert.AreEqual("Текст", _transport.Messages[0].Body);
    }

    [TestMethod]
    public async Task SendAsync_ExplicitRecipient_OverridesDefault()
    {
        await _service.SendAsync(new EmailMessage("s", "b", "other@test.local"));

        Assert.AreEqual("other@test.local", _transport.Messages[0].To);
    }

    [TestMethod]
    public async Task SendAsync_NewLinesInSubject_AreRemoved()
    {
        await _service.SendAsync(new EmailMessage("Тема\r\nBcc: evil@x.com", "b"));

        string subject = _transport.Messages[0].Subject;
        Assert.IsFalse(subject.Contains('\r') || subject.Contains('\n'));
    }

    [TestMethod]
    public async Task SendAsync_VeryLongSubject_IsTruncated()
    {
        await _service.SendAsync(new EmailMessage(new string('a', 1000), "b"));

        Assert.AreEqual(200, _transport.Messages[0].Subject.Length);
    }

    [TestMethod]
    public async Task SendAsync_TransportFails_WrapsInEmailSendExceptionAndLogs()
    {
        _transport.ToThrow = new InvalidOperationException("connection refused");

        var ex = await AssertEx.ThrowsAsync<EmailSendException>(() => _service.SendAsync(new EmailMessage("s", "b")));

        Assert.IsInstanceOfType(ex.InnerException, typeof(InvalidOperationException));
        Assert.AreEqual(1, _logger.Errors.Count);
        Assert.IsFalse(ex.Message.Contains("connection refused"));
    }

    [TestMethod]
    public async Task SendAsync_InvalidRecipientAddress_ThrowsEmailSendException()
    {
        await AssertEx.ThrowsAsync<EmailSendException>(() => _service.SendAsync(new EmailMessage("s", "b", "not an address")));
        Assert.AreEqual(0, _transport.Messages.Count);
    }

    [TestMethod]
    public async Task SendAsync_Cancellation_IsNotWrapped()
    {
        _transport.ToThrow = new OperationCanceledException();

        await AssertEx.ThrowsAsync<OperationCanceledException>(() => _service.SendAsync(new EmailMessage("s", "b")));
    }

    [TestMethod]
    public async Task SendAsync_EmptySubjectOrBody_ThrowsArgumentException()
    {
        await AssertEx.ThrowsAsync<ArgumentException>(() => _service.SendAsync(new EmailMessage(" ", "b")));
        await AssertEx.ThrowsAsync<ArgumentException>(() => _service.SendAsync(new EmailMessage("s", "")));
    }

    [TestMethod]
    public async Task SendAsync_NullMessage_ThrowsArgumentNullException()
    {
        await AssertEx.ThrowsAsync<ArgumentNullException>(() => _service.SendAsync(null!));
    }

    [TestMethod]
    public void Constructor_NullDependencies_Throw()
    {
        AssertEx.Throws<ArgumentNullException>(() => new EmailService(null!, _transport));
        AssertEx.Throws<ArgumentNullException>(() => new EmailService(new EmailSettings(), null!));
    }

    [TestMethod]
    public void GetPassword_ReadsFromEnvironmentVariable()
    {
        const string variable = "MHS_TEST_SMTP_PASSWORD";
        Environment.SetEnvironmentVariable(variable, "p@ss");
        try
        {
            Assert.AreEqual("p@ss", new EmailSettings { PasswordEnvironmentVariable = variable }.GetPassword());
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, null);
        }
    }

    [TestMethod]
    public void GetPassword_NotConfigured_ReturnsNull()
    {
        Assert.IsNull(new EmailSettings { PasswordEnvironmentVariable = "" }.GetPassword());
        Assert.IsNull(new EmailSettings { PasswordEnvironmentVariable = "MHS_SURELY_NOT_SET_12345" }.GetPassword());
    }

    [TestMethod]
    [DataRow("Network", true)]
    [DataRow("network", true)]
    [DataRow("PickupDirectory", false)]
    public void IsNetworkMode_IsCaseInsensitive(string mode, bool expected)
    {
        Assert.AreEqual(expected, new EmailSettings { DeliveryMode = mode }.IsNetworkMode);
    }
}
