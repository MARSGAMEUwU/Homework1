using MiniHttpServer.ORM;
using MiniHttpServer.ORM.Mapping;
using MiniHttpServer.ORM.Sql;
using MiniHttpServer.Services;

namespace MiniHttpServer.UnitTests.Services;

[TestClass]
public class UnconfiguredSqlExecutorTests
{
    [TestMethod]
    public async Task ExecuteNonQueryAsync_ThrowsOrmException()
    {
        var executor = new UnconfiguredSqlExecutor();

        await AssertEx.ThrowsAsync<OrmException>(() => executor.ExecuteNonQueryAsync(new SqlCommandSpec("DELETE", null)));
    }

    [TestMethod]
    public async Task OrmContext_OverIt_FailsWithOrmExceptionOnFirstUse()
    {
        var orm = new OrmContext(new UnconfiguredSqlExecutor());

        await AssertEx.ThrowsAsync<OrmException>(() => orm.GetAllAsync<MiniHttpServer.Models.User>("Users"));
        await AssertEx.ThrowsAsync<OrmException>(() => orm.DeleteAsync("Users", 1));
    }
}
