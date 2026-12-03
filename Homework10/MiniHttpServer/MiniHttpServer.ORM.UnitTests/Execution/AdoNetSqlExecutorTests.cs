using System.Data.Common;
using MiniHttpServer.ORM.Execution;
using MiniHttpServer.ORM.Sql;

namespace MiniHttpServer.ORM.UnitTests.Execution;

[TestClass]
public class AdoNetSqlExecutorTests
{
    private sealed class NullFactory : IDbConnectionFactory
    {
        public DbConnection CreateConnection() => throw new InvalidOperationException("not used");
    }

    [TestMethod]
    public void Constructor_NullFactory_Throws()
    {
        AssertEx.Throws<ArgumentNullException>(() => new AdoNetSqlExecutor(null!));
    }

    [DataTestMethod]
    [DataRow(0)]
    [DataRow(-5)]
    public void Constructor_NonPositiveTimeout_Throws(int timeout)
    {
        AssertEx.Throws<ArgumentOutOfRangeException>(() => new AdoNetSqlExecutor(new NullFactory(), timeout));
    }

    [TestMethod]
    public async Task ExecuteNonQueryAsync_NullCommand_Throws()
    {
        var executor = new AdoNetSqlExecutor(new NullFactory());

        await AssertEx.ThrowsAsync<ArgumentNullException>(() => executor.ExecuteNonQueryAsync(null!));
    }
}
