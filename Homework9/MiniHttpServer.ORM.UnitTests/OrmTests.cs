using System.Data;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Npgsql;

[assembly: 
    DoNotParallelize]

namespace MiniHttpServer.ORM.UnitTests;

public class User
{
    public int Id { get; set; }
    public string? Name { get; set; }
}

public class Product
{
    public decimal Price { get; set; }
}

[TestClass]
public class OrmTests
{
    [TestMethod]
    [DataRow("Users")]
    [DataRow("_table2")]
    public void ValidTableNameIsQuoted(string name)
    {
        // Arrange
        string expected = $"\"{name}\"";

        // Act
        string actual = OrmContext.EscapeIdentifier(name);

        // Assert
        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("2Users")]
    [DataRow("Users;")]
    [DataRow("User.Name")]
    public void InvalidNameIsRejected(string name)
    {
        // Arrange: недопустимое имя передаётся через DataRow.

        // Act
        Action escape = () => OrmContext.EscapeIdentifier(name);

        // Assert
        Assert.ThrowsExactly<ArgumentException>(escape);
    }

    [TestMethod]
    public async Task MapsColumnsByName()
    {
        // Arrange
        using var table = new DataTable();
        table.Columns.Add("NAME", typeof(string));
        table.Columns.Add("Id", typeof(short));
        table.Rows.Add("Alex", (short)7);
        table.Rows.Add(DBNull.Value, (short)8);

        using var reader = table.CreateDataReader();

        // Act
        var users = await OrmContext.ReadRowsAsync<User>(reader);

        // Assert
        Assert.HasCount(2, users);
        Assert.AreEqual(7, users[0].Id);
        Assert.AreEqual("Alex", users[0].Name);
        Assert.IsNull(users[1].Name);
    }

    [TestMethod]
    public async Task ConvertsPriceToDecimal()
    {
        // Arrange
        using var table = new DataTable();
        table.Columns.Add("Price", typeof(int));
        table.Rows.Add(25);
        using var reader = table.CreateDataReader();

        // Act
        var products = await OrmContext.ReadRowsAsync<Product>(reader);

        // Assert
        Assert.AreEqual(25m, products.Single().Price);
    }

    [TestMethod]
    public void InsertUsesParameterAndSkipsGeneratedId()
    {
        // Arrange
        using var command = new NpgsqlCommand();
        var user = new User { Id = 99, Name = "O'Brien" };

        // Act
        OrmContext.SetInsertCommand(command, "\"Users\"", user, true);

        // Assert
        Assert.AreEqual("INSERT INTO \"Users\" (\"Name\") VALUES (@p0)", command.CommandText);
        Assert.AreEqual("O'Brien", command.Parameters["p0"].Value);
    }

    [TestMethod]
    public void UpdateUsesIdOnlyInWhere()
    {
        // Arrange
        using var command = new NpgsqlCommand();
        var user = new User { Id = 99, Name = "Maria" };

        // Act
        OrmContext.SetUpdateCommand(command, "\"Users\"", 7, user);

        // Assert
        Assert.AreEqual("UPDATE \"Users\" SET \"Name\" = @p0 WHERE \"Id\" = @id", command.CommandText);
        Assert.AreEqual("Maria", command.Parameters["p0"].Value);
        Assert.AreEqual(7, command.Parameters["id"].Value);
    }

    [TestMethod]
    public void DeleteUsesIdParameter()
    {
        // Arrange
        using var command = new NpgsqlCommand();

        // Act
        OrmContext.SetDeleteCommand(command, "\"Products\"", 3);

        // Assert
        Assert.AreEqual("DELETE FROM \"Products\" WHERE \"Id\" = @id", command.CommandText);
        Assert.AreEqual(3, command.Parameters["id"].Value);
    }

    [TestMethod]
    public void CannotUpdateModelWithOnlyId()
    {
        // Arrange
        using var command = new NpgsqlCommand();
        var user = new { Id = 1 };

        // Act
        Action update = () => OrmContext.SetUpdateCommand(command, "\"Users\"", 1, user);

        // Assert
        Assert.ThrowsExactly<ArgumentException>(update);
    }
}
