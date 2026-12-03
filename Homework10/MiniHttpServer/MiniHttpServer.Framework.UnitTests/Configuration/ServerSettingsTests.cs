using MiniHttpServer.Framework.Configuration;

namespace MiniHttpServer.Framework.UnitTests.Configuration;

[TestClass]
public class ServerSettingsTests
{
    [TestMethod]
    public void Prefix_DefaultSettings_ListensOnRoot()
    {
        // Act
        string prefix = new ServerSettings().Prefix;

        // Assert
        Assert.AreEqual("http://127.0.0.1:8888/", prefix);
    }

    [TestMethod]
    [DataRow("connection", "http://127.0.0.1:9000/connection/", "/connection")]
    [DataRow("/connection/", "http://127.0.0.1:9000/connection/", "/connection")]
    [DataRow("a/b", "http://127.0.0.1:9000/a/b/", "/a/b")]
    [DataRow("", "http://127.0.0.1:9000/", "")]
    [DataRow("/", "http://127.0.0.1:9000/", "")]
    public void Prefix_And_BasePath_FollowPathSetting(string path, string expectedPrefix, string expectedBase)
    {
        // Arrange
        var settings = new ServerSettings { Port = 9000, Path = path };

        // Act / Assert
        Assert.AreEqual(expectedPrefix, settings.Prefix);
        Assert.AreEqual(expectedBase, settings.BasePath);
    }

    [TestMethod]
    public void Prefix_ChangedPort_IsReflectedWithoutCodeChanges()
    {
        // Arrange
        var settings = new ServerSettings { Host = "localhost", Port = 5050 };

        // Act / Assert
        Assert.AreEqual("http://localhost:5050/", settings.Prefix);
    }

    [TestMethod]
    public void Validate_DefaultSettings_HasNoErrors()
    {
        // Act
        IReadOnlyList<string> errors = new ServerSettings().Validate();

        // Assert
        Assert.AreEqual(0, errors.Count);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(65536)]
    public void Validate_PortOutOfRange_ReportsError(int port)
    {
        // Act
        IReadOnlyList<string> errors = new ServerSettings { Port = port }.Validate();

        // Assert
        Assert.AreEqual(1, errors.Count);
        StringAssert.Contains(errors[0], "Port");
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("  ")]
    [DataRow("local host")]
    [DataRow("http://x")]
    public void Validate_InvalidHost_ReportsError(string host)
    {
        // Act
        IReadOnlyList<string> errors = new ServerSettings { Host = host }.Validate();

        // Assert
        Assert.IsTrue(errors.Any(e => e.StartsWith("Host")));
    }

    [TestMethod]
    public void Validate_SeveralProblems_ReportsAllOfThem()
    {
        // Arrange
        var settings = new ServerSettings
        {
            Port = 0,
            PublicDirectoryPath = "",
            TemplatesDirectoryPath = "",
            DefaultDocument = "a/b.html",
            MaxConcurrentRequests = 0,
            MaxRequestBodyBytes = -1,
            ShutdownTimeoutSeconds = -1,
            Path = "a b"
        };

        // Act
        IReadOnlyList<string> errors = settings.Validate();

        // Assert
        Assert.AreEqual(8, errors.Count);
    }

    [TestMethod]
    public void EnsureValid_InvalidSettings_ThrowsWithAllMessages()
    {
        // Arrange
        var settings = new ServerSettings { Port = 0, MaxConcurrentRequests = 0 };

        // Act
        var ex = AssertEx.Throws<InvalidOperationException>(() => settings.EnsureValid());

        // Assert
        StringAssert.Contains(ex.Message, "Port");
        StringAssert.Contains(ex.Message, "MaxConcurrentRequests");
    }

    [TestMethod]
    public void EnsureValid_ValidSettings_DoesNotThrow()
    {
        // Act
        new ServerSettings().EnsureValid();
    }

    [TestMethod]
    public void ResolvePath_RelativePath_IsResolvedAgainstApplicationDirectory()
    {
        // Act
        string path = new ServerSettings().ResolvePath("static");

        // Assert
        Assert.AreEqual(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "static")), path);
    }

    [TestMethod]
    public void ResolvePath_AbsolutePath_IsKept()
    {
        // Arrange
        string absolute = Path.Combine(Path.GetTempPath(), "mhs-abs");

        // Act
        string path = new ServerSettings().ResolvePath(absolute);

        // Assert
        Assert.AreEqual(Path.GetFullPath(absolute), path);
    }
}
