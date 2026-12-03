using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;

namespace MiniHttpServer.ORM.UnitTests;

[TestClass]
public class PostgresTests
{
    [TestMethod]
    [TestCategory("Integration")]
    public async Task UserCrud()
    {
        // Arrange
        string? settings = Environment.GetEnvironmentVariable("ORM_TEST_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(settings))
            Assert.Inconclusive("Для запуска укажите ORM_TEST_CONNECTION_STRING тестовой базы PostgreSQL.");

        var orm = new OrmContext(settings);
        string table = "users_" + Guid.NewGuid().ToString("N");
        await using var connection = new NpgsqlConnection(settings);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"CREATE TABLE {table} (\"Id\" int GENERATED ALWAYS AS IDENTITY PRIMARY KEY, \"Name\" text)";
        await command.ExecuteNonQueryAsync();
        try
        {
            // Act
            var before = await orm.GetAllAsync<User>(table);
            int inserted = await orm.InsertAsync(table, new User { Name = "Alex" });
            var user = (await orm.GetAllAsync<User>(table)).Single();
            int changed = await orm.UpdateAsync(table, user.Id, new User { Name = "Maria" });
            var updated = await orm.GetByIdAsync<User>(table, user.Id);
            int deleted = await orm.DeleteAsync(table, user.Id);
            var afterDelete = await orm.GetByIdAsync<User>(table, user.Id);
            int deletedAgain = await orm.DeleteAsync(table, user.Id);

            // Assert
            Assert.IsEmpty(before);
            Assert.AreEqual(1, inserted);
            Assert.AreEqual("Alex", user.Name);
            Assert.AreEqual(1, changed);
            Assert.IsNotNull(updated);
            Assert.AreEqual("Maria", updated.Name);
            Assert.AreEqual(1, deleted);
            Assert.IsNull(afterDelete);
            Assert.AreEqual(0, deletedAgain);
        }
        finally
        {
            command.CommandText = $"DROP TABLE {table}";
            await command.ExecuteNonQueryAsync();
        }
    }
}
