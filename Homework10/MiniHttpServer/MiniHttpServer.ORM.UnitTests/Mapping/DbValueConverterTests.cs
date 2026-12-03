using MiniHttpServer.ORM.Mapping;
using MiniHttpServer.ORM.UnitTests.Fakes;

namespace MiniHttpServer.ORM.UnitTests.Mapping;

[TestClass]
public class DbValueConverterTests
{
    [DataTestMethod]
    [DataRow(typeof(string))]
    [DataRow(typeof(int))]
    [DataRow(typeof(int?))]
    [DataRow(typeof(long))]
    [DataRow(typeof(decimal))]
    [DataRow(typeof(bool))]
    [DataRow(typeof(DateTime))]
    [DataRow(typeof(DateTime?))]
    [DataRow(typeof(Guid))]
    [DataRow(typeof(byte[]))]
    [DataRow(typeof(Role))]
    [DataRow(typeof(Role?))]
    public void IsSupportedType_ScalarTypes_ReturnsTrue(Type type)
    {
        Assert.IsTrue(DbValueConverter.IsSupportedType(type));
    }

    [DataTestMethod]
    [DataRow(typeof(List<int>))]
    [DataRow(typeof(TestUser))]
    [DataRow(typeof(uint))]
    [DataRow(typeof(object))]
    public void IsSupportedType_ComplexTypes_ReturnsFalse(Type type)
    {
        Assert.IsFalse(DbValueConverter.IsSupportedType(type));
    }

    [TestMethod]
    public void IsSupportedType_Null_Throws()
    {
        AssertEx.Throws<ArgumentNullException>(() => DbValueConverter.IsSupportedType(null!));
    }

    [TestMethod]
    public void ToDbValue_Null_ReturnsNull()
    {
        Assert.IsNull(DbValueConverter.ToDbValue(null));
    }

    [TestMethod]
    public void ToDbValue_Enum_ReturnsUnderlyingNumber()
    {
        object? value = DbValueConverter.ToDbValue(Role.Admin);

        Assert.IsInstanceOfType(value, typeof(int));
        Assert.AreEqual(2, value);
    }

    [TestMethod]
    public void ToDbValue_Char_ReturnsString()
    {
        Assert.AreEqual("x", DbValueConverter.ToDbValue('x'));
    }

    [TestMethod]
    public void ToDbValue_PlainValues_AreReturnedAsIs()
    {
        Assert.AreEqual("abc", DbValueConverter.ToDbValue("abc"));
        Assert.AreEqual(12.5m, DbValueConverter.ToDbValue(12.5m));
        Assert.AreEqual(7, DbValueConverter.ToDbValue(7));
    }

    [TestMethod]
    public void FromDbValue_SameType_ReturnsSameValue()
    {
        Assert.AreEqual("abc", DbValueConverter.FromDbValue("abc", typeof(string)));
    }

    [TestMethod]
    public void FromDbValue_LongToInt_Converts()
    {
        object result = DbValueConverter.FromDbValue(42L, typeof(int));

        Assert.IsInstanceOfType(result, typeof(int));
        Assert.AreEqual(42, result);
    }

    [TestMethod]
    public void FromDbValue_IntToDecimal_Converts()
    {
        Assert.AreEqual(5m, DbValueConverter.FromDbValue(5, typeof(decimal)));
    }

    [TestMethod]
    public void FromDbValue_NullableTarget_UsesUnderlyingType()
    {
        object result = DbValueConverter.FromDbValue(5L, typeof(int?));

        Assert.AreEqual(5, result);
    }

    [TestMethod]
    public void FromDbValue_StringToGuid_Parses()
    {
        var guid = Guid.NewGuid();

        Assert.AreEqual(guid, DbValueConverter.FromDbValue(guid.ToString(), typeof(Guid)));
    }

    [TestMethod]
    public void FromDbValue_DateTimeToDateOnly_Converts()
    {
        object result = DbValueConverter.FromDbValue(new DateTime(2024, 5, 17, 13, 0, 0), typeof(DateOnly));

        Assert.AreEqual(new DateOnly(2024, 5, 17), result);
    }

    [TestMethod]
    public void FromDbValue_TimeSpanToTimeOnly_Converts()
    {
        object result = DbValueConverter.FromDbValue(new TimeSpan(10, 30, 0), typeof(TimeOnly));

        Assert.AreEqual(new TimeOnly(10, 30), result);
    }

    [TestMethod]
    public void FromDbValue_DateTimeToDateTimeOffset_Converts()
    {
        var source = new DateTime(2024, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        object result = DbValueConverter.FromDbValue(source, typeof(DateTimeOffset));

        Assert.AreEqual(new DateTimeOffset(source), result);
    }

    [TestMethod]
    public void FromDbValue_StringToEnum_ParsesIgnoringCase()
    {
        Assert.AreEqual(Role.Admin, DbValueConverter.FromDbValue("admin", typeof(Role)));
    }

    [TestMethod]
    public void FromDbValue_NumberToEnum_Converts()
    {
        Assert.AreEqual(Role.User, DbValueConverter.FromDbValue(1, typeof(Role)));
        Assert.AreEqual(Role.Admin, DbValueConverter.FromDbValue(2L, typeof(Role?)));
    }

    [TestMethod]
    public void FromDbValue_StringToChar_RequiresSingleSymbol()
    {
        Assert.AreEqual('z', DbValueConverter.FromDbValue("z", typeof(char)));
        AssertEx.Throws<FormatException>(() => DbValueConverter.FromDbValue("zz", typeof(char)));
    }

    [TestMethod]
    public void FromDbValue_BadString_ThrowsFormatException()
    {
        AssertEx.Throws<FormatException>(() => DbValueConverter.FromDbValue("abc", typeof(int)));
    }

    [TestMethod]
    public void FromDbValue_TooBigNumber_ThrowsOverflowException()
    {
        AssertEx.Throws<OverflowException>(() => DbValueConverter.FromDbValue(300L, typeof(byte)));
    }

    [TestMethod]
    public void FromDbValue_NullArguments_Throw()
    {
        AssertEx.Throws<ArgumentNullException>(() => DbValueConverter.FromDbValue(null!, typeof(int)));
        AssertEx.Throws<ArgumentNullException>(() => DbValueConverter.FromDbValue(1, null!));
    }
}
