using MiniHttpServer.Framework.Configuration;

namespace MiniHttpServer.Framework.UnitTests.Configuration;

[TestClass]
public class ConfigurationManagerTests
{
    private sealed class SmtpSection
    {
        public string Host { get; set; } = "default-host";

        public int Port { get; set; } = 25;
    }

    [TestMethod]
    public void FromJson_FullDocument_ReadsAllSettings()
    {
        // Arrange
        string json = """
            { "Host": "localhost", "Port": 9090, "Path": "connection", "PublicDirectoryPath": "site",
              "TemplatesDirectoryPath": "tpl", "MaxConcurrentRequests": 5 }
            """;

        // Act
        ServerSettings settings = ConfigurationManager.FromJson(json).Settings;

        // Assert
        Assert.AreEqual("localhost", settings.Host);
        Assert.AreEqual(9090, settings.Port);
        Assert.AreEqual("connection", settings.Path);
        Assert.AreEqual("site", settings.PublicDirectoryPath);
        Assert.AreEqual("tpl", settings.TemplatesDirectoryPath);
        Assert.AreEqual(5, settings.MaxConcurrentRequests);
    }

    [TestMethod]
    public void FromJson_MissingProperties_UseDefaults()
    {
        // Act
        ServerSettings settings = ConfigurationManager.FromJson("{}").Settings;

        // Assert
        Assert.AreEqual(8888, settings.Port);
        Assert.AreEqual("static", settings.PublicDirectoryPath);
    }

    [TestMethod]
    public void FromJson_PropertyNames_AreCaseInsensitive()
    {
        // Act
        ServerSettings settings = ConfigurationManager.FromJson("{ \"port\": 7000 }").Settings;

        // Assert
        Assert.AreEqual(7000, settings.Port);
    }

    [TestMethod]
    public void FromJson_CommentsAndTrailingCommas_AreAllowed()
    {
        // Arrange
        string json = "{ // порт\n \"Port\": 7001, }";

        // Act
        ServerSettings settings = ConfigurationManager.FromJson(json).Settings;

        // Assert
        Assert.AreEqual(7001, settings.Port);
    }

    [TestMethod]
    public void FromJson_InvalidJson_ThrowsInvalidOperationException()
    {
        // Act / Assert
        AssertEx.Throws<InvalidOperationException>(() => ConfigurationManager.FromJson("{ not json"));
    }

    [TestMethod]
    public void FromJson_RootIsNotObject_ThrowsInvalidOperationException()
    {
        // Act / Assert
        AssertEx.Throws<InvalidOperationException>(() => ConfigurationManager.FromJson("[1,2]"));
    }

    [TestMethod]
    public void FromJson_WrongPropertyType_ThrowsInvalidOperationException()
    {
        // Act / Assert
        AssertEx.Throws<InvalidOperationException>(() => ConfigurationManager.FromJson("{ \"Port\": \"abc\" }"));
    }

    [TestMethod]
    public void FromJson_InvalidValues_ThrowsInvalidOperationExceptionWithDescription()
    {
        // Act
        var ex = AssertEx.Throws<InvalidOperationException>(() => ConfigurationManager.FromJson("{ \"Port\": 0 }"));

        // Assert
        StringAssert.Contains(ex.Message, "Port");
    }

    [TestMethod]
    public void FromJson_Null_ThrowsArgumentNullException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => ConfigurationManager.FromJson(null!));
    }

    [TestMethod]
    public void GetSection_ExistingSection_IsDeserialized()
    {
        // Arrange
        ConfigurationManager manager = ConfigurationManager.FromJson("{ \"Smtp\": { \"Host\": \"mail.local\", \"Port\": 587 } }");

        // Act
        SmtpSection section = manager.GetSection<SmtpSection>("Smtp");

        // Assert
        Assert.AreEqual("mail.local", section.Host);
        Assert.AreEqual(587, section.Port);
    }

    [TestMethod]
    public void GetSection_MissingSection_ReturnsDefaults()
    {
        // Act
        SmtpSection section = ConfigurationManager.FromJson("{}").GetSection<SmtpSection>("Smtp");

        // Assert
        Assert.AreEqual("default-host", section.Host);
        Assert.AreEqual(25, section.Port);
    }

    [TestMethod]
    public void GetSection_SectionIsNotObject_ReturnsDefaults()
    {
        // Act
        SmtpSection section = ConfigurationManager.FromJson("{ \"Smtp\": 5 }").GetSection<SmtpSection>("Smtp");

        // Assert
        Assert.AreEqual(25, section.Port);
    }

    [TestMethod]
    public void GetSection_InvalidSectionContent_ThrowsInvalidOperationException()
    {
        // Arrange
        ConfigurationManager manager = ConfigurationManager.FromJson("{ \"Smtp\": { \"Port\": \"x\" } }");

        // Act / Assert
        AssertEx.Throws<InvalidOperationException>(() => manager.GetSection<SmtpSection>("Smtp"));
    }

    [TestMethod]
    public void FromFile_ExistingFile_ReadsSettings()
    {
        // Arrange
        using var temp = new TemporaryDirectory();
        string path = temp.WriteFile("settings.json", "{ \"Port\": 8123 }");

        // Act
        ConfigurationManager manager = ConfigurationManager.FromFile(path);

        // Assert
        Assert.AreEqual(8123, manager.Settings.Port);
    }

    [TestMethod]
    public void FromFile_MissingFile_ThrowsFileNotFoundException()
    {
        // Act / Assert
        AssertEx.Throws<FileNotFoundException>(() => ConfigurationManager.FromFile(Path.Combine(Path.GetTempPath(), "no-such-settings.json")));
    }

    [TestMethod]
    public void Instance_AccessedTwice_ReturnsSameObjectLoadedOnce()
    {
        // Arrange
        using var temp = new TemporaryDirectory();
        string path = temp.WriteFile("settings.json", "{ \"Port\": 9191 }");
        string? previous = Environment.GetEnvironmentVariable(ConfigurationManager.SettingsPathVariable);
        Environment.SetEnvironmentVariable(ConfigurationManager.SettingsPathVariable, path);

        try
        {
            // Act
            ConfigurationManager first = ConfigurationManager.Instance;
            File.WriteAllText(path, "{ \"Port\": 9292 }");
            ConfigurationManager second = ConfigurationManager.Instance;

            // Assert: файл прочитан один раз, изменения на диске не подхватываются.
            Assert.AreSame(first, second);
            Assert.AreSame(first.Settings, second.Settings);
            Assert.AreEqual(9191, second.Settings.Port);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ConfigurationManager.SettingsPathVariable, previous);
        }
    }
}
