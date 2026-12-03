using MiniHttpServer.ORM.Sql;

namespace MiniHttpServer.ORM.UnitTests.Sql;

[TestClass]
public class SqlIdentifierTests
{
    [TestMethod]
    [DataRow("Users")]
    [DataRow("users")]
    [DataRow("_private")]
    [DataRow("table_1")]
    [DataRow("A")]
    [DataRow("public.users")]
    [DataRow("Sales.Orders_2024")]
    public void IsValid_AllowedNames_ReturnsTrue(string name)
    {
        // Act / Assert
        Assert.IsTrue(SqlIdentifier.IsValid(name));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("1users")]
    [DataRow("user name")]
    [DataRow("users;")]
    [DataRow("users; DROP TABLE users")]
    [DataRow("users--")]
    [DataRow("users\"")]
    [DataRow("\"users\"")]
    [DataRow("[users]")]
    [DataRow("users)")]
    [DataRow("a.b.c")]
    [DataRow(".users")]
    [DataRow("users.")]
    [DataRow("us-ers")]
    [DataRow("пользователи")]
    [DataRow("users\n")]
    [DataRow("users\0")]
    public void IsValid_DangerousOrMalformedNames_ReturnsFalse(string name)
    {
        // Act / Assert
        Assert.IsFalse(SqlIdentifier.IsValid(name));
    }

    [TestMethod]
    public void IsValid_Null_ReturnsFalse()
    {
        Assert.IsFalse(SqlIdentifier.IsValid(null));
    }

    [TestMethod]
    public void IsValid_NameOf63Characters_ReturnsTrue()
    {
        Assert.IsTrue(SqlIdentifier.IsValid(new string('a', SqlIdentifier.MaxPartLength)));
    }

    [TestMethod]
    public void IsValid_NameOf64Characters_ReturnsFalse()
    {
        Assert.IsFalse(SqlIdentifier.IsValid(new string('a', SqlIdentifier.MaxPartLength + 1)));
    }

    [TestMethod]
    public void Quote_SimpleName_IsLowerCasedAndQuotedByDefault()
    {
        // Act
        string quoted = SqlIdentifier.Quote("Users");

        // Assert
        Assert.AreEqual("\"users\"", quoted);
    }

    [TestMethod]
    public void Quote_AsIsPolicy_KeepsCase()
    {
        Assert.AreEqual("\"Users\"", SqlIdentifier.Quote("Users", OrmNamingPolicy.AsIs));
    }

    [TestMethod]
    public void Quote_SchemaQualifiedName_QuotesEachPart()
    {
        Assert.AreEqual("\"public\".\"users\"", SqlIdentifier.Quote("Public.Users"));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("users; DROP TABLE users")]
    [DataRow("a.b.c")]
    [DataRow(null)]
    public void Quote_InvalidName_ThrowsArgumentException(string? name)
    {
        // Act / Assert
        AssertEx.Throws<ArgumentException>(() => SqlIdentifier.Quote(name));
    }

    [TestMethod]
    [DataRow("a", true)]
    [DataRow("a.b", false)]
    [DataRow("", false)]
    public void IsValidPart_DotsAreNotAllowedInsideAPart(string part, bool expected)
    {
        Assert.AreEqual(expected, SqlIdentifier.IsValidPart(part));
    }
}
