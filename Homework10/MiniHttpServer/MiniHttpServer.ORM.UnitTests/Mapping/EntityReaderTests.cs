using System.Data;
using MiniHttpServer.ORM.Mapping;
using MiniHttpServer.ORM.UnitTests.Fakes;

namespace MiniHttpServer.ORM.UnitTests.Mapping;

[TestClass]
public class EntityReaderTests
{
    private static List<T> Read<T>(DataTable table)
        where T : class, new()
    {
        EntityMetadata metadata = EntityMetadataProvider.Get<T>(OrmNamingPolicy.LowerCase);
        using DataTableReader reader = table.CreateDataReader();
        var entityReader = new EntityReader<T>(metadata, reader);
        return entityReader.ReadAll(reader);
    }

    [TestMethod]
    public void ReadAll_Users_MapsEveryColumn()
    {
        DataTable table = Tables.Users(new object[] { 1, "Alex", "a@x.com", 30 }, new object[] { 2, "Maria", "m@x.com", 25 });

        List<TestUser> users = Read<TestUser>(table);

        Assert.AreEqual(2, users.Count);
        Assert.AreEqual(1, users[0].Id);
        Assert.AreEqual("Alex", users[0].Name);
        Assert.AreEqual("a@x.com", users[0].Email);
        Assert.AreEqual(30, users[0].Age);
        Assert.AreEqual("Maria", users[1].Name);
    }

    [TestMethod]
    public void ReadAll_EmptyTable_ReturnsEmptyList()
    {
        Assert.AreEqual(0, Read<TestUser>(Tables.Users()).Count);
    }

    [TestMethod]
    public void ReadAll_ColumnNamesAreCaseInsensitive()
    {
        var table = new DataTable();
        table.Columns.Add("ID", typeof(int));
        table.Columns.Add("NAME", typeof(string));
        table.Rows.Add(5, "Upper");

        List<TestUser> users = Read<TestUser>(table);

        Assert.AreEqual(5, users[0].Id);
        Assert.AreEqual("Upper", users[0].Name);
    }

    [TestMethod]
    public void ReadAll_ExtraColumnsAreIgnored_MissingColumnsKeepDefaults()
    {
        var table = new DataTable();
        table.Columns.Add("id", typeof(int));
        table.Columns.Add("unknown", typeof(string));
        table.Rows.Add(3, "ignored");

        List<TestUser> users = Read<TestUser>(table);

        Assert.AreEqual(3, users[0].Id);
        Assert.AreEqual(string.Empty, users[0].Name);
        Assert.AreEqual(0, users[0].Age);
    }

    [TestMethod]
    public void ReadAll_Null_ForNullableProperties_GivesNull()
    {
        var table = new DataTable();
        table.Columns.Add("id", typeof(int));
        table.Columns.Add("nickname", typeof(string));
        table.Columns.Add("score", typeof(int));
        table.Columns.Add("birthday", typeof(DateTime));
        table.Rows.Add(1, DBNull.Value, DBNull.Value, DBNull.Value);

        NullableModel model = Read<NullableModel>(table).Single();

        Assert.IsNull(model.Nickname);
        Assert.IsNull(model.Score);
        Assert.IsNull(model.Birthday);
    }

    [TestMethod]
    public void ReadAll_Null_ForNonNullableValueType_KeepsDefault()
    {
        var table = new DataTable();
        table.Columns.Add("id", typeof(int));
        table.Columns.Add("age", typeof(int));
        table.Rows.Add(1, DBNull.Value);

        Assert.AreEqual(0, Read<TestUser>(table).Single().Age);
    }

    [TestMethod]
    public void ReadAll_NotNullValuesInNullableProperties_AreSet()
    {
        var table = new DataTable();
        table.Columns.Add("id", typeof(int));
        table.Columns.Add("score", typeof(int));
        table.Rows.Add(1, 99);

        Assert.AreEqual(99, Read<NullableModel>(table).Single().Score);
    }

    [TestMethod]
    public void ReadAll_ConvertsTypes()
    {
        var table = new DataTable();
        table.Columns.Add("id", typeof(int));
        table.Columns.Add("big", typeof(long));
        table.Columns.Add("day", typeof(DateTime));
        table.Columns.Add("token", typeof(string));
        var guid = Guid.NewGuid();
        table.Rows.Add(1, 10_000_000_000L, new DateTime(2024, 2, 29), guid.ToString());

        RichModel model = Read<RichModel>(table).Single();

        Assert.AreEqual(10_000_000_000L, model.Big);
        Assert.AreEqual(new DateOnly(2024, 2, 29), model.Day);
        Assert.AreEqual(guid, model.Token);
    }

    [TestMethod]
    public void ReadAll_EnumFromNumberAndString()
    {
        var table = new DataTable();
        table.Columns.Add("id", typeof(int));
        table.Columns.Add("role", typeof(int));
        table.Columns.Add("backup", typeof(string));
        table.Rows.Add(1, 2, "guest");

        RoleModel model = Read<RoleModel>(table).Single();

        Assert.AreEqual(Role.Admin, model.Role);
        Assert.AreEqual(Role.Guest, model.Backup);
    }

    [TestMethod]
    public void ReadAll_BadValue_ThrowsMappingExceptionWithDetails()
    {
        var table = new DataTable();
        table.Columns.Add("id", typeof(int));
        table.Columns.Add("age", typeof(string));
        table.Rows.Add(1, "abc");

        OrmMappingException ex = AssertEx.Throws<OrmMappingException>(() => Read<TestUser>(table));

        StringAssert.Contains(ex.Message, "age");
        StringAssert.Contains(ex.Message, "TestUser.Age");
        Assert.IsInstanceOfType(ex.InnerException, typeof(FormatException));
    }

    [TestMethod]
    public void ReadAll_DifferentModels_UseOwnMetadata()
    {
        List<TestProduct> products = Read<TestProduct>(Tables.Products(new object[] { 1, "Mouse", 9.99m }));

        Assert.AreEqual("Mouse", products[0].Name);
        Assert.AreEqual(9.99m, products[0].Price);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        EntityMetadata metadata = EntityMetadataProvider.Get<TestUser>(OrmNamingPolicy.LowerCase);
        using DataTableReader reader = Tables.Users().CreateDataReader();

        AssertEx.Throws<ArgumentNullException>(() => new EntityReader<TestUser>(null!, reader));
        AssertEx.Throws<ArgumentNullException>(() => new EntityReader<TestUser>(metadata, null!));
    }
}
