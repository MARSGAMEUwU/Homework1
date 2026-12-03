using MiniHttpServer.Framework.Routing;
using MiniHttpServer.Framework.UnitTests.Fakes;

namespace MiniHttpServer.Framework.UnitTests.Routing;

[TestClass]
public class ParameterBinderTests
{
    private static readonly RouteTable Table = RouteTable.FromTypes(new[] { typeof(SampleController) });

    private static RouteDescriptor Route(string method, string path) => Table.Match(method, path).Route!;

    private static Dictionary<string, string> Values(params (string Name, string Value)[] pairs)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach ((string name, string value) in pairs)
        {
            result[name] = value;
        }

        return result;
    }

    [TestMethod]
    public void Bind_QueryValues_AreConvertedToParameterTypes()
    {
        // Arrange
        RouteDescriptor route = Route("GET", "/sample/add");

        // Act
        BindingResult result = ParameterBinder.Bind(route, Values(("a", "2"), ("b", "3")));

        // Assert
        Assert.IsTrue(result.Success);
        CollectionAssert.AreEqual(new object?[] { 2, 3 }, result.Arguments);
    }

    [TestMethod]
    public void Bind_ParameterNames_AreMatchedIgnoringCase()
    {
        // Arrange
        RouteDescriptor route = Route("GET", "/sample/add");

        // Act
        BindingResult result = ParameterBinder.Bind(route, Values(("A", "10"), ("B", "20")));

        // Assert
        Assert.IsTrue(result.Success);
        CollectionAssert.AreEqual(new object?[] { 10, 20 }, result.Arguments);
    }

    [TestMethod]
    public void Bind_MissingRequiredParameter_ReturnsErrorWithParameterName()
    {
        // Arrange
        RouteDescriptor route = Route("GET", "/sample/add");

        // Act
        BindingResult result = ParameterBinder.Bind(route, Values(("a", "1")));

        // Assert
        Assert.IsFalse(result.Success);
        StringAssert.Contains(result.Error, "'b'");
    }

    [TestMethod]
    public void Bind_InvalidNumber_ReturnsErrorWithParameterNameAndType()
    {
        // Arrange
        RouteDescriptor route = Route("GET", "/sample/add");

        // Act
        BindingResult result = ParameterBinder.Bind(route, Values(("a", "abc"), ("b", "1")));

        // Assert
        Assert.IsFalse(result.Success);
        StringAssert.Contains(result.Error, "'a'");
        StringAssert.Contains(result.Error, "Int32");
    }

    [TestMethod]
    public void Bind_NumberOutOfRange_ReturnsError()
    {
        // Arrange
        RouteDescriptor route = Route("GET", "/sample/add");

        // Act
        BindingResult result = ParameterBinder.Bind(route, Values(("a", "99999999999"), ("b", "1")));

        // Assert
        Assert.IsFalse(result.Success);
    }

    [TestMethod]
    public void Bind_MissingNullableValueType_PassesNull()
    {
        // Act
        BindingResult result = ParameterBinder.Bind(Route("GET", "/sample/optional"), Values());

        // Assert
        Assert.IsTrue(result.Success);
        Assert.IsNull(result.Arguments[0]);
    }

    [TestMethod]
    public void Bind_ProvidedNullableValueType_PassesValue()
    {
        // Act
        BindingResult result = ParameterBinder.Bind(Route("GET", "/sample/optional"), Values(("page", "5")));

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(5, result.Arguments[0]);
    }

    [TestMethod]
    public void Bind_EmptyValueForNonStringParameter_IsTreatedAsMissing()
    {
        // Act
        BindingResult optional = ParameterBinder.Bind(Route("GET", "/sample/optional"), Values(("page", "")));
        BindingResult required = ParameterBinder.Bind(Route("GET", "/sample/add"), Values(("a", ""), ("b", "1")));

        // Assert
        Assert.IsTrue(optional.Success);
        Assert.IsNull(optional.Arguments[0]);
        Assert.IsFalse(required.Success);
    }

    [TestMethod]
    public void Bind_MissingParameterWithDefault_UsesDefaultValue()
    {
        // Act
        BindingResult result = ParameterBinder.Bind(Route("GET", "/sample/withdefault"), Values());

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(10, result.Arguments[0]);
    }

    [TestMethod]
    public void Bind_ProvidedParameterWithDefault_UsesProvidedValue()
    {
        // Act
        BindingResult result = ParameterBinder.Bind(Route("GET", "/sample/withdefault"), Values(("size", "20")));

        // Assert
        Assert.AreEqual(20, result.Arguments[0]);
    }

    [TestMethod]
    public void Bind_RequiredStringMissing_ReturnsError()
    {
        // Act
        BindingResult result = ParameterBinder.Bind(Route("GET", "/sample/greet"), Values());

        // Assert
        Assert.IsFalse(result.Success);
        StringAssert.Contains(result.Error, "'name'");
    }

    [TestMethod]
    public void Bind_OptionalStringMissing_PassesDefault()
    {
        // Act
        BindingResult result = ParameterBinder.Bind(Route("GET", "/sample/greet"), Values(("name", "Alex")));

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual("Alex", result.Arguments[0]);
        Assert.IsNull(result.Arguments[1]);
    }

    [TestMethod]
    public void Bind_EmptyStringValue_IsPassedAsEmptyString()
    {
        // Act
        BindingResult result = ParameterBinder.Bind(Route("GET", "/sample/greet"), Values(("name", "")));

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(string.Empty, result.Arguments[0]);
    }

    [TestMethod]
    public void Bind_EnumParameter_IsConvertedByName()
    {
        // Act
        BindingResult result = ParameterBinder.Bind(Route("GET", "/sample/paint"), Values(("color", "green")));

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(Color.Green, result.Arguments[0]);
    }

    [TestMethod]
    public void Bind_CancellationTokenParameter_IsFilledByFramework()
    {
        // Arrange
        using var source = new CancellationTokenSource();

        // Act
        BindingResult result = ParameterBinder.Bind(Route("GET", "/sample/cancelable"), Values(), source.Token);

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(source.Token, result.Arguments[0]);
    }

    [TestMethod]
    public void Bind_ActionWithoutParameters_ReturnsEmptyArguments()
    {
        // Act
        BindingResult result = ParameterBinder.Bind(Route("GET", "/sample/index"), Values(("ignored", "1")));

        // Assert
        Assert.IsTrue(result.Success);
        Assert.AreEqual(0, result.Arguments.Length);
    }
}
