using MiniHttpServer.Framework.Routing;
using MiniHttpServer.Framework.UnitTests.Fakes;

namespace MiniHttpServer.Framework.UnitTests.Routing;

[TestClass]
public class ValueConverterTests
{
    [TestMethod]
    [DataRow(typeof(int), "42", 42)]
    [DataRow(typeof(int), "-7", -7)]
    [DataRow(typeof(long), "9000000000", 9000000000L)]
    [DataRow(typeof(short), "12", (short)12)]
    [DataRow(typeof(byte), "255", (byte)255)]
    [DataRow(typeof(double), "1.5", 1.5)]
    [DataRow(typeof(float), "2.5", 2.5f)]
    [DataRow(typeof(string), "text", "text")]
    [DataRow(typeof(bool), "true", true)]
    public void TryConvert_ValidValue_ReturnsTypedResult(Type type, string raw, object expected)
    {
        // Act
        bool ok = ValueConverter.TryConvert(raw, type, out object? value);

        // Assert
        Assert.IsTrue(ok);
        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow("true", true)]
    [DataRow("TRUE", true)]
    [DataRow("on", true)]
    [DataRow("1", true)]
    [DataRow("yes", true)]
    [DataRow("false", false)]
    [DataRow("off", false)]
    [DataRow("0", false)]
    [DataRow("no", false)]
    public void TryConvert_BooleanSynonyms_AreRecognized(string raw, bool expected)
    {
        // Act
        bool ok = ValueConverter.TryConvert(raw, typeof(bool), out object? value);

        // Assert
        Assert.IsTrue(ok);
        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    [DataRow(typeof(int), "abc")]
    [DataRow(typeof(int), "1.5")]
    [DataRow(typeof(int), "99999999999")]
    [DataRow(typeof(int), "")]
    [DataRow(typeof(byte), "256")]
    [DataRow(typeof(double), "x")]
    [DataRow(typeof(bool), "maybe")]
    [DataRow(typeof(Guid), "not-a-guid")]
    [DataRow(typeof(DateTime), "yesterday-ish")]
    [DataRow(typeof(Color), "Blue")]
    [DataRow(typeof(Color), "99")]
    [DataRow(typeof(Uri), "http://x")]
    public void TryConvert_InvalidValue_ReturnsFalse(Type type, string raw)
    {
        // Act
        bool ok = ValueConverter.TryConvert(raw, type, out object? value);

        // Assert
        Assert.IsFalse(ok);
        Assert.IsNull(value);
    }

    [TestMethod]
    public void TryConvert_Decimal_UsesInvariantCulture()
    {
        // Act
        bool ok = ValueConverter.TryConvert("2.50", typeof(decimal), out object? value);

        // Assert
        Assert.IsTrue(ok);
        Assert.AreEqual(2.50m, value);
    }

    [TestMethod]
    public void TryConvert_Guid_ParsesValue()
    {
        // Arrange
        Guid expected = Guid.NewGuid();

        // Act
        bool ok = ValueConverter.TryConvert(expected.ToString(), typeof(Guid), out object? value);

        // Assert
        Assert.IsTrue(ok);
        Assert.AreEqual(expected, value);
    }

    [TestMethod]
    public void TryConvert_IsoDate_ParsesValue()
    {
        // Act
        bool ok = ValueConverter.TryConvert("2026-11-13T10:30:00", typeof(DateTime), out object? value);

        // Assert
        Assert.IsTrue(ok);
        Assert.AreEqual(new DateTime(2026, 11, 13, 10, 30, 0), value);
    }

    [TestMethod]
    [DataRow("Green")]
    [DataRow("green")]
    [DataRow("1")]
    public void TryConvert_EnumNameOrDefinedNumber_ReturnsEnumValue(string raw)
    {
        // Act
        bool ok = ValueConverter.TryConvert(raw, typeof(Color), out object? value);

        // Assert
        Assert.IsTrue(ok);
        Assert.AreEqual(Color.Green, value);
    }

    [TestMethod]
    public void TryConvert_NullableTarget_ReturnsUnderlyingValue()
    {
        // Act
        bool ok = ValueConverter.TryConvert("7", typeof(int?), out object? value);

        // Assert
        Assert.IsTrue(ok);
        Assert.AreEqual(7, value);
    }
}
