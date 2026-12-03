using MiniHttpServer.ORM.Execution;
using MiniHttpServer.ORM.UnitTests.Fakes;

namespace MiniHttpServer.ORM.UnitTests;

[TestClass]
public class OrmContextTests
{
    private static (OrmContext Orm, FakeSqlExecutor Fake) Create(OrmOptions? options = null)
    {
        var fake = new FakeSqlExecutor();
        return (new OrmContext(fake, options), fake);
    }

    // ---------- GetAll / GetById ----------

    [TestMethod]
    public async Task GetAllAsync_ReturnsMappedRows_AndSendsSelect()
    {
        var (orm, fake) = Create();
        fake.Result = Tables.Users(new object[] { 1, "Alex", "a@x.com", 30 }, new object[] { 2, "Maria", "m@x.com", 25 });

        IReadOnlyList<TestUser> users = await orm.GetAllAsync<TestUser>("Users");

        Assert.AreEqual(2, users.Count);
        Assert.AreEqual("Maria", users[1].Name);
        Assert.AreEqual("SELECT * FROM \"users\" ORDER BY \"id\"", fake.Commands.Single().Text);
    }

    [TestMethod]
    public async Task GetAllAsync_EmptyTable_ReturnsEmptyList()
    {
        var (orm, _) = Create();

        Assert.AreEqual(0, (await orm.GetAllAsync<TestUser>("users")).Count);
    }

    [TestMethod]
    public async Task GetByIdAsync_Found_ReturnsEntity_AndPassesIdAsParameter()
    {
        var (orm, fake) = Create();
        fake.Result = Tables.Users(new object[] { 7, "Ivan", "i@x.com", 40 });

        TestUser? user = await orm.GetByIdAsync<TestUser>("users", 7);

        Assert.IsNotNull(user);
        Assert.AreEqual("Ivan", user!.Name);
        var command = fake.Commands.Single();
        Assert.IsFalse(command.Text.Contains("7"));
        Assert.AreEqual(7, command.Parameters.Single().Value);
    }

    [TestMethod]
    public async Task GetByIdAsync_NotFound_ReturnsNull()
    {
        var (orm, _) = Create();

        Assert.IsNull(await orm.GetByIdAsync<TestUser>("users", 999));
    }

    // ---------- Insert ----------

    [TestMethod]
    public async Task InsertAsync_BuildsParameterizedInsert_AndReturnsAffectedRows()
    {
        var (orm, fake) = Create();
        fake.AffectedRows = 1;

        int affected = await orm.InsertAsync("users", new TestUser { Name = "Alex", Email = "a@x.com", Age = 30 });

        Assert.AreEqual(1, affected);
        var command = fake.Commands.Single();
        Assert.AreEqual("INSERT INTO \"users\" (\"name\", \"email\", \"age\") VALUES (@name, @email, @age)", command.Text);
        CollectionAssert.AreEqual(new object?[] { "Alex", "a@x.com", 30 }, command.Parameters.Select(p => p.Value).ToArray());
    }

    [TestMethod]
    public async Task InsertAsync_UsesRuntimeType_WhenCalledWithObject()
    {
        var (orm, fake) = Create();
        object entity = new TestProduct { Name = "Mouse", Price = 9.5m };

        await orm.InsertAsync("products", entity);

        StringAssert.Contains(fake.Commands.Single().Text, "\"price\"");
    }

    [TestMethod]
    public async Task InsertAsync_NullEntity_Throws()
    {
        var (orm, fake) = Create();

        await AssertEx.ThrowsAsync<ArgumentNullException>(() => orm.InsertAsync<TestUser>("users", null!));
        Assert.AreEqual(0, fake.Commands.Count);
    }

    [TestMethod]
    public async Task InsertAsync_InjectionInValue_StaysInParameter()
    {
        var (orm, fake) = Create();

        await orm.InsertAsync("users", new TestUser { Name = "x'); DROP TABLE users;--" });

        var command = fake.Commands.Single();
        Assert.IsFalse(command.Text.Contains("DROP"));
        Assert.IsTrue(command.Parameters.Any(p => (p.Value as string)!.Contains("DROP")));
    }

    // ---------- Update ----------

    [TestMethod]
    public async Task UpdateAsync_BuildsUpdate_WithIdFromArgument_AndWithoutChangingKey()
    {
        var (orm, fake) = Create();

        int affected = await orm.UpdateAsync("users", 5, new TestUser { Id = 100, Name = "N", Email = "e", Age = 1 });

        Assert.AreEqual(1, affected);
        var command = fake.Commands.Single();
        Assert.AreEqual("UPDATE \"users\" SET \"name\" = @name, \"email\" = @email, \"age\" = @age WHERE \"id\" = @id", command.Text);
        Assert.AreEqual(5, command.Parameters.Single(p => p.Name == "id").Value);
    }

    [TestMethod]
    public async Task UpdateAsync_MissingRow_ReturnsZero()
    {
        var (orm, fake) = Create();
        fake.AffectedRows = 0;

        Assert.AreEqual(0, await orm.UpdateAsync("users", 404, new TestUser { Name = "N" }));
    }

    [TestMethod]
    public async Task UpdateAsync_ModelWithOnlyId_ThrowsOrmException()
    {
        var (orm, fake) = Create();

        await AssertEx.ThrowsAsync<OrmException>(() => orm.UpdateAsync("t", 1, new OnlyIdModel()));
        Assert.AreEqual(0, fake.Commands.Count);
    }

    [TestMethod]
    public async Task UpdateAsync_NullEntity_Throws()
    {
        var (orm, _) = Create();

        await AssertEx.ThrowsAsync<ArgumentNullException>(() => orm.UpdateAsync<TestUser>("users", 1, null!));
    }

    // ---------- Delete ----------

    [TestMethod]
    public async Task DeleteAsync_BuildsDelete_AndReturnsAffectedRows()
    {
        var (orm, fake) = Create();

        int affected = await orm.DeleteAsync("users", 3);

        Assert.AreEqual(1, affected);
        Assert.AreEqual("DELETE FROM \"users\" WHERE \"id\" = @id", fake.Commands.Single().Text);
        Assert.AreEqual(3, fake.Commands.Single().Parameters.Single().Value);
    }

    [TestMethod]
    public async Task DeleteAsync_MissingRow_ReturnsZero()
    {
        var (orm, fake) = Create();
        fake.AffectedRows = 0;

        Assert.AreEqual(0, await orm.DeleteAsync("users", 12345));
    }

    // ---------- Validation of table names ----------

    [DataTestMethod]
    [DataRow("")]
    [DataRow("  ")]
    [DataRow("users; DROP TABLE users")]
    [DataRow("users--")]
    [DataRow("\"users\"")]
    [DataRow("1users")]
    [DataRow("us ers")]
    public async Task AllOperations_InvalidTableName_ThrowArgumentException_AndSendNothing(string table)
    {
        var (orm, fake) = Create();

        await AssertEx.ThrowsAsync<ArgumentException>(() => orm.GetAllAsync<TestUser>(table));
        await AssertEx.ThrowsAsync<ArgumentException>(() => orm.GetByIdAsync<TestUser>(table, 1));
        await AssertEx.ThrowsAsync<ArgumentException>(() => orm.InsertAsync(table, new TestUser()));
        await AssertEx.ThrowsAsync<ArgumentException>(() => orm.UpdateAsync(table, 1, new TestUser()));
        await AssertEx.ThrowsAsync<ArgumentException>(() => orm.DeleteAsync(table, 1));

        Assert.AreEqual(0, fake.Commands.Count);
    }

    // ---------- Options ----------

    [TestMethod]
    public async Task AsIsPolicy_KeepsCaseOfNames()
    {
        var (orm, fake) = Create(new OrmOptions { NamingPolicy = OrmNamingPolicy.AsIs });

        await orm.DeleteAsync("Users", 1);

        Assert.AreEqual("DELETE FROM \"Users\" WHERE \"Id\" = @Id", fake.Commands.Single().Text);
    }

    // ---------- Errors, cancellation ----------

    [TestMethod]
    public async Task OrmException_FromExecutor_IsPropagated()
    {
        var (orm, fake) = Create();
        fake.ToThrow = new OrmException("db down");

        OrmException ex = await AssertEx.ThrowsAsync<OrmException>(() => orm.GetAllAsync<TestUser>("users"));

        Assert.AreEqual("db down", ex.Message);
    }

    [TestMethod]
    public async Task CancellationToken_IsPassedToExecutor()
    {
        var (orm, fake) = Create();
        using var cts = new CancellationTokenSource();

        await orm.DeleteAsync("users", 1, cts.Token);
        await orm.GetAllAsync<TestUser>("users", cts.Token);

        Assert.IsTrue(fake.Tokens.All(t => t == cts.Token));
        Assert.AreEqual(2, fake.Tokens.Count);
    }

    // ---------- Several models and concurrency ----------

    [TestMethod]
    public async Task TwoModels_WorkThroughOneContext()
    {
        var (orm, fake) = Create();
        fake.Result = Tables.Products(new object[] { 1, "Mouse", 9.99m });

        IReadOnlyList<TestProduct> products = await orm.GetAllAsync<TestProduct>("products");
        await orm.InsertAsync("users", new TestUser { Name = "A" });

        Assert.AreEqual(9.99m, products[0].Price);
        Assert.AreEqual(2, fake.Commands.Count);
    }

    [TestMethod]
    public async Task ParallelCalls_AreIndependent()
    {
        var (orm, fake) = Create();

        await Task.WhenAll(Enumerable.Range(1, 50).Select(i => orm.UpdateAsync("users", i, new TestUser { Name = "n" + i })));

        Assert.AreEqual(50, fake.Commands.Count);
        CollectionAssert.AreEquivalent(
            Enumerable.Range(1, 50).Cast<object?>().ToArray(),
            fake.Commands.Select(c => c.Parameters.Single(p => p.Name == "id").Value).ToArray());
    }

    // ---------- Constructors ----------

    [TestMethod]
    public void Constructor_NullExecutor_Throws()
    {
        AssertEx.Throws<ArgumentNullException>(() => new OrmContext((ISqlExecutor)null!));
    }

    [DataTestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void Constructor_EmptyConnectionString_ThrowsArgumentException(string connectionString)
    {
        AssertEx.Throws<ArgumentException>(() => new OrmContext(connectionString));
    }

    [TestMethod]
    public void Constructor_ValidConnectionString_DoesNotConnect()
    {
        // Подключение откроется только при первой операции, поэтому недоступный сервер не мешает созданию.
        var orm = new OrmContext("Host=127.0.0.1;Port=1;Database=none;Username=none");

        Assert.IsNotNull(orm);
    }
}
