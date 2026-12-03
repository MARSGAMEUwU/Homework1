using MiniHttpServer.Framework.Routing;

namespace MiniHttpServer.Framework.UnitTests.Routing;

[TestClass]
public class FormUrlEncodedParserTests
{
    [TestMethod]
    public void Parse_TwoPairs_ReturnsBothValues()
    {
        // Act
        var result = FormUrlEncodedParser.Parse("a=1&b=2");

        // Assert
        Assert.AreEqual(2, result.Count);
        Assert.AreEqual("1", result["a"]);
        Assert.AreEqual("2", result["b"]);
    }

    [TestMethod]
    public void Parse_PlusSign_IsDecodedAsSpace()
    {
        // Act
        var result = FormUrlEncodedParser.Parse("name=John+Smith");

        // Assert
        Assert.AreEqual("John Smith", result["name"]);
    }

    [TestMethod]
    public void Parse_PercentEncodedUtf8_IsDecoded()
    {
        // Act
        var result = FormUrlEncodedParser.Parse("name=%D0%90%D0%BB%D0%B5%D0%BA%D1%81&sign=%26%3D%25");

        // Assert
        Assert.AreEqual("Алекс", result["name"]);
        Assert.AreEqual("&=%", result["sign"]);
    }

    [TestMethod]
    public void Parse_EncodedPlus_IsKeptAsPlus()
    {
        // Act
        var result = FormUrlEncodedParser.Parse("expr=1%2B1");

        // Assert
        Assert.AreEqual("1+1", result["expr"]);
    }

    [TestMethod]
    public void Parse_RepeatedName_KeepsFirstValue()
    {
        // Act
        var result = FormUrlEncodedParser.Parse("a=1&a=2");

        // Assert
        Assert.AreEqual(1, result.Count);
        Assert.AreEqual("1", result["a"]);
    }

    [TestMethod]
    public void Parse_NameWithoutValue_ReturnsEmptyString()
    {
        // Act
        var result = FormUrlEncodedParser.Parse("flag&x=1");

        // Assert
        Assert.AreEqual(string.Empty, result["flag"]);
        Assert.AreEqual("1", result["x"]);
    }

    [TestMethod]
    public void Parse_ValueContainingEquals_KeepsRemainder()
    {
        // Act
        var result = FormUrlEncodedParser.Parse("a=b=c");

        // Assert
        Assert.AreEqual("b=c", result["a"]);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("&&&")]
    [DataRow("=value")]
    public void Parse_EmptyOrNamelessInput_ReturnsEmptyDictionary(string? input)
    {
        // Act
        var result = FormUrlEncodedParser.Parse(input);

        // Assert
        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public void Parse_NamesAreCaseInsensitive()
    {
        // Act
        var result = FormUrlEncodedParser.Parse("DemoUser=x");

        // Assert
        Assert.AreEqual("x", result["demouser"]);
    }

    [TestMethod]
    public void Parse_InvalidPercentSequence_DoesNotThrow()
    {
        // Act
        var result = FormUrlEncodedParser.Parse("a=%ZZ");

        // Assert
        Assert.AreEqual("%ZZ", result["a"]);
    }
}
