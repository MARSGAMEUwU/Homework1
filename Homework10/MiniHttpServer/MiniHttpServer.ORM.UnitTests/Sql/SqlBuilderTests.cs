using MiniHttpServer.ORM.Mapping;
using MiniHttpServer.ORM.Sql;
using MiniHttpServer.ORM.UnitTests.Fakes;

namespace MiniHttpServer.ORM.UnitTests.Sql;

[TestClass]
public class SqlBuilderTests
{
    private readonly SqlBuilder _builder = new();

    private static EntityMetadata Meta<T>(OrmNamingPolicy policy = OrmNamingPolicy.LowerCase) =>
        EntityMetadata.Create(typeof(T), policy);

    private static object? Param(SqlCommandSpec command, string name) =>
        command.Parameters.Single(p => p.Name == name).Value;

    // ---------- SELECT ----------

    [TestMethod]
    public void BuildSelectAll_ModelWithId_OrdersByKey()
    {
        // Act
        SqlCommandSpec command = _builder.BuildSelectAll("Users", Meta<TestUser>());

        // Assert
        Assert.AreEqual("SELECT * FROM \"users\" ORDER BY \"id\"", command.Text);
        Assert.AreEqual(0, command.Parameters.Count);
    }

    [TestMethod]
    public void BuildSelectAll_ModelWithoutId_HasNoOrderBy()
    {
        // Act
        SqlCommandSpec command = _builder.BuildSelectAll("Things", Meta<NoKeyModel>());

        // Assert
        Assert.AreEqual("SELECT * FROM \"things\"", command.Text);
    }

    [TestMethod]
    public void BuildSelectAll_AsIsPolicy_KeepsCaseOfTableAndKey()
    {
        // Arrange
        var builder = new SqlBuilder(OrmNamingPolicy.AsIs);

        // Act
        SqlCommandSpec command = builder.BuildSelectAll("Users", Meta<TestUser>(OrmNamingPolicy.AsIs));

        // Assert
        Assert.AreEqual("SELECT * FROM \"Users\" ORDER BY \"Id\"", command.Text);
    }

    [TestMethod]
    public void BuildSelectAll_SchemaQualifiedTable_QuotesBothParts()
    {
        // Act
        SqlCommandSpec command = _builder.BuildSelectAll("public.users", Meta<TestUser>());

        // Assert
        Assert.AreEqual("SELECT * FROM \"public\".\"users\" ORDER BY \"id\"", command.Text);
    }

    [TestMethod]
    public void BuildSelectById_PassesIdAsParameter()
    {
        // Act
        SqlCommandSpec command = _builder.BuildSelectById("Users", Meta<TestUser>(), 42);

        // Assert
        Assert.AreEqual("SELECT * FROM \"users\" WHERE \"id\" = @id", command.Text);
        Assert.AreEqual(1, command.Parameters.Count);
        Assert.AreEqual(42, Param(command, "id"));
    }

    // ---------- INSERT ----------

    [TestMethod]
    public void BuildInsert_NewUser_ExcludesIdAndUsesParameters()
    {
        // Arrange
        var user = new TestUser { Name = "Oleg", Email = "oleg@example.com", Age = 22 };

        // Act
        SqlCommandSpec command = _builder.BuildInsert("Users", Meta<TestUser>(), user);

        // Assert
        Assert.AreEqual("INSERT INTO \"users\" (\"name\", \"email\", \"age\") VALUES (@name, @email, @age)", command.Text);
        Assert.AreEqual(3, command.Parameters.Count);
        Assert.AreEqual("Oleg", Param(command, "name"));
        Assert.AreEqual("oleg@example.com", Param(command, "email"));
        Assert.AreEqual(22, Param(command, "age"));
    }

    [TestMethod]
    public void BuildInsert_ExplicitId_IsIncluded()
    {
        // Arrange
        var user = new TestUser { Id = 7, Name = "Oleg", Email = "o@x.com", Age = 22 };

        // Act
        SqlCommandSpec command = _builder.BuildInsert("Users", Meta<TestUser>(), user);

        // Assert
        Assert.AreEqual("INSERT INTO \"users\" (\"id\", \"name\", \"email\", \"age\") VALUES (@id, @name, @email, @age)", command.Text);
        Assert.AreEqual(7, Param(command, "id"));
    }

    [TestMethod]
    public void BuildInsert_ValuesNeverAppearInSqlText()
    {
        // Arrange
        var user = new TestUser { Name = "Robert'); DROP TABLE users;--", Email = "e@x.com", Age = 1 };

        // Act
        SqlCommandSpec command = _builder.BuildInsert("Users", Meta<TestUser>(), user);

        // Assert
        Assert.IsFalse(command.Text.Contains("Robert"));
        Assert.IsFalse(command.Text.Contains("DROP"));
        Assert.AreEqual("Robert'); DROP TABLE users;--", Param(command, "name"));
    }

    [TestMethod]
    public void BuildInsert_NullProperty_IsPassedAsNullParameter()
    {
        // Arrange
        var model = new NullableModel { Nickname = null, Score = null };

        // Act
        SqlCommandSpec command = _builder.BuildInsert("Profiles", Meta<NullableModel>(), model);

        // Assert
        Assert.IsNull(Param(command, "nickname"));
        Assert.IsNull(Param(command, "score"));
        Assert.IsNull(Param(command, "birthday"));
    }

    [TestMethod]
    public void BuildInsert_EnumProperty_IsPassedAsNumber()
    {
        // Arrange
        var model = new RoleModel { Role = Role.Admin, Backup = null };

        // Act
        SqlCommandSpec command = _builder.BuildInsert("Members", Meta<RoleModel>(), model);

        // Assert
        Assert.AreEqual(2, Param(command, "role"));
        Assert.IsNull(Param(command, "backup"));
    }

    [TestMethod]
    public void BuildInsert_ModelWithOnlyZeroId_UsesDefaultValues()
    {
        // Act
        SqlCommandSpec command = _builder.BuildInsert("Empty", Meta<OnlyIdModel>(), new OnlyIdModel());

        // Assert
        Assert.AreEqual("INSERT INTO \"empty\" DEFAULT VALUES", command.Text);
        Assert.AreEqual(0, command.Parameters.Count);
    }

    [TestMethod]
    public void BuildInsert_AttributesAreRespected()
    {
        // Arrange
        var model = new AttributesModel { Name = "Alex", Temporary = "skip me" };

        // Act
        SqlCommandSpec command = _builder.BuildInsert("People", Meta<AttributesModel>(), model);

        // Assert
        Assert.AreEqual("INSERT INTO \"people\" (\"full_name\") VALUES (@full_name)", command.Text);
        Assert.AreEqual("Alex", Param(command, "full_name"));
    }

    [TestMethod]
    public void BuildInsert_DifferentModel_UsesItsOwnColumns()
    {
        // Act
        SqlCommandSpec command = _builder.BuildInsert("Products", Meta<TestProduct>(), new TestProduct { Name = "Mouse", Price = 19.5m });

        // Assert
        Assert.AreEqual("INSERT INTO \"products\" (\"name\", \"price\") VALUES (@name, @price)", command.Text);
        Assert.AreEqual(19.5m, Param(command, "price"));
    }

    // ---------- UPDATE ----------

    [TestMethod]
    public void BuildUpdate_User_SetsAllColumnsExceptIdAndFiltersByKey()
    {
        // Arrange
        var user = new TestUser { Name = "Oleg", Email = "newoleg@example.com", Age = 23 };

        // Act
        SqlCommandSpec command = _builder.BuildUpdate("Users", Meta<TestUser>(), 1, user);

        // Assert
        Assert.AreEqual(
            "UPDATE \"users\" SET \"name\" = @name, \"email\" = @email, \"age\" = @age WHERE \"id\" = @id",
            command.Text);
        Assert.AreEqual(4, command.Parameters.Count);
        Assert.AreEqual("newoleg@example.com", Param(command, "email"));
        Assert.AreEqual(23, Param(command, "age"));
        Assert.AreEqual(1, Param(command, "id"));
    }

    [TestMethod]
    public void BuildUpdate_EntityHasDifferentId_PrimaryKeyIsNotChanged()
    {
        // Arrange
        var user = new TestUser { Id = 99, Name = "Oleg", Email = "o@x.com", Age = 20 };

        // Act
        SqlCommandSpec command = _builder.BuildUpdate("Users", Meta<TestUser>(), 5, user);

        // Assert
        string setPart = command.Text.Substring(0, command.Text.IndexOf(" WHERE", StringComparison.Ordinal));
        Assert.IsFalse(setPart.Contains("\"id\""), "Id не должен попадать в SET");
        Assert.AreEqual(5, Param(command, "id"), "в WHERE используется id из аргумента, а не из объекта");
        Assert.IsFalse(command.Parameters.Any(p => Equals(p.Value, 99)));
    }

    [TestMethod]
    public void BuildUpdate_ValuesNeverAppearInSqlText()
    {
        // Arrange
        var user = new TestUser { Name = "x' OR '1'='1", Email = "e@x.com", Age = 1 };

        // Act
        SqlCommandSpec command = _builder.BuildUpdate("Users", Meta<TestUser>(), 1, user);

        // Assert
        Assert.IsFalse(command.Text.Contains("OR '1'"));
    }

    [TestMethod]
    public void BuildUpdate_ModelWithOnlyId_ThrowsOrmException()
    {
        // Act / Assert
        AssertEx.Throws<OrmException>(() => _builder.BuildUpdate("Empty", Meta<OnlyIdModel>(), 1, new OnlyIdModel()));
    }

    [TestMethod]
    public void BuildUpdate_ModelWithoutIdProperty_StillFiltersByIdColumn()
    {
        // Act
        SqlCommandSpec command = _builder.BuildUpdate("Things", Meta<NoKeyModel>(), 3, new NoKeyModel { Title = "t" });

        // Assert
        Assert.AreEqual("UPDATE \"things\" SET \"title\" = @title WHERE \"id\" = @id", command.Text);
    }

    // ---------- DELETE ----------

    [TestMethod]
    public void BuildDelete_UsesParameterizedKeyFilter()
    {
        // Act
        SqlCommandSpec command = _builder.BuildDelete("Users", 10);

        // Assert
        Assert.AreEqual("DELETE FROM \"users\" WHERE \"id\" = @id", command.Text);
        Assert.AreEqual(10, Param(command, "id"));
    }

    [TestMethod]
    public void BuildDelete_AsIsPolicy_KeepsCase()
    {
        // Act
        SqlCommandSpec command = new SqlBuilder(OrmNamingPolicy.AsIs).BuildDelete("Users", 1);

        // Assert
        Assert.AreEqual("DELETE FROM \"Users\" WHERE \"Id\" = @Id", command.Text);
    }

    // ---------- Недопустимые и пустые входные данные ----------

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("users; DROP TABLE users")]
    [DataRow("users\"")]
    [DataRow("1users")]
    [DataRow("a.b.c")]
    public void AllBuilders_InvalidTableName_ThrowArgumentException(string table)
    {
        // Arrange
        EntityMetadata metadata = Meta<TestUser>();
        var user = new TestUser { Name = "a", Email = "b", Age = 1 };

        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => _builder.BuildSelectAll(table, metadata));
        AssertEx.Throws<ArgumentException>(() => _builder.BuildSelectById(table, metadata, 1));
        AssertEx.Throws<ArgumentException>(() => _builder.BuildInsert(table, metadata, user));
        AssertEx.Throws<ArgumentException>(() => _builder.BuildUpdate(table, metadata, 1, user));
        AssertEx.Throws<ArgumentException>(() => _builder.BuildDelete(table, 1));
    }

    [TestMethod]
    public void AllBuilders_NullTableName_ThrowArgumentException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => _builder.BuildDelete(null!, 1));
    }

    [TestMethod]
    public void BuildInsertAndUpdate_NullEntity_ThrowArgumentNullException()
    {
        // Arrange
        EntityMetadata metadata = Meta<TestUser>();

        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => _builder.BuildInsert("Users", metadata, null!));
        AssertEx.Throws<ArgumentNullException>(() => _builder.BuildUpdate("Users", metadata, 1, null!));
    }

    [TestMethod]
    public void Builders_NullMetadata_ThrowArgumentNullException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => _builder.BuildSelectAll("Users", null!));
        AssertEx.Throws<ArgumentNullException>(() => _builder.BuildInsert("Users", null!, new TestUser()));
    }
}
