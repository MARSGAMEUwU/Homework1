using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Services;

namespace MiniHttpServer.UnitTests.Services;

[TestClass]
[DoNotParallelize]
public class DatabaseSettingsTests
{
    private string? _original;

    [TestInitialize]
    public void Setup() => _original = Environment.GetEnvironmentVariable(DatabaseSettings.ConnectionStringVariable);

    [TestCleanup]
    public void Cleanup() => Environment.SetEnvironmentVariable(DatabaseSettings.ConnectionStringVariable, _original);

    [TestMethod]
    public void Resolve_NoEnvironmentVariable_UsesSettings()
    {
        Environment.SetEnvironmentVariable(DatabaseSettings.ConnectionStringVariable, null);

        Assert.AreEqual("Host=a", DatabaseSettings.ResolveConnectionString(new ServerSettings { ConnectionString = "Host=a" }));
    }

    [TestMethod]
    public void Resolve_EnvironmentVariable_WinsOverSettings()
    {
        Environment.SetEnvironmentVariable(DatabaseSettings.ConnectionStringVariable, "Host=env");

        Assert.AreEqual("Host=env", DatabaseSettings.ResolveConnectionString(new ServerSettings { ConnectionString = "Host=a" }));
    }

    [TestMethod]
    public void Resolve_BlankEnvironmentVariable_IsIgnored()
    {
        Environment.SetEnvironmentVariable(DatabaseSettings.ConnectionStringVariable, "   ");

        Assert.AreEqual("Host=a", DatabaseSettings.ResolveConnectionString(new ServerSettings { ConnectionString = "Host=a" }));
    }

    [TestMethod]
    public void Resolve_NullSettings_Throws()
    {
        AssertEx.Throws<ArgumentNullException>(() => DatabaseSettings.ResolveConnectionString(null!));
    }
}
