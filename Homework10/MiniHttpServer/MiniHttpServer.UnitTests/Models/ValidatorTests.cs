using MiniHttpServer.Models;

namespace MiniHttpServer.UnitTests.Models;

[TestClass]
public class ValidatorTests
{
    [TestMethod]
    public void UserValidator_ValidData_ReturnsNull()
    {
        Assert.IsNull(UserValidator.Validate("Alex", "alex@example.com", 20));
    }

    [DataTestMethod]
    [DataRow(null, "a@x.com", 20)]
    [DataRow("", "a@x.com", 20)]
    [DataRow("Alex", null, 20)]
    [DataRow("Alex", "plain", 20)]
    [DataRow("Alex", "@x.com", 20)]
    [DataRow("Alex", "a@", 20)]
    [DataRow("Alex", "a@@x.com", 20)]
    [DataRow("Alex", "a b@x.com", 20)]
    [DataRow("Alex", "a@x.com", -1)]
    [DataRow("Alex", "a@x.com", 151)]
    public void UserValidator_InvalidData_ReturnsMessage(string? name, string? email, int age)
    {
        Assert.IsNotNull(UserValidator.Validate(name, email, age));
    }

    [TestMethod]
    public void UserValidator_Boundaries()
    {
        Assert.IsNull(UserValidator.Validate(new string('a', 100), "a@x.com", 0));
        Assert.IsNull(UserValidator.Validate("A", "a@x.com", 150));
        Assert.IsNotNull(UserValidator.Validate(new string('a', 101), "a@x.com", 1));
        Assert.IsNotNull(UserValidator.Validate("A", new string('a', 250) + "@x.com", 1));
    }

    [TestMethod]
    public void ProductValidator_ValidData_ReturnsNull()
    {
        Assert.IsNull(ProductValidator.Validate("Mouse", 0m));
        Assert.IsNull(ProductValidator.Validate("Mouse", ProductValidator.MaxPrice));
    }

    [TestMethod]
    public void ProductValidator_InvalidData_ReturnsMessage()
    {
        Assert.IsNotNull(ProductValidator.Validate("", 1));
        Assert.IsNotNull(ProductValidator.Validate(null, 1));
        Assert.IsNotNull(ProductValidator.Validate(new string('a', 201), 1));
        Assert.IsNotNull(ProductValidator.Validate("Mouse", -0.01m));
        Assert.IsNotNull(ProductValidator.Validate("Mouse", ProductValidator.MaxPrice + 0.01m));
    }
}
