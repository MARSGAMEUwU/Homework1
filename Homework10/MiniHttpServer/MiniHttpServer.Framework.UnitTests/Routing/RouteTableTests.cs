using MiniHttpServer.Framework.Routing;
using MiniHttpServer.Framework.UnitTests.Fakes;

namespace MiniHttpServer.Framework.UnitTests.Routing;

[TestClass]
public class RouteTableTests
{
    private static RouteTable BuildSampleTable()
    {
        return RouteTable.FromTypes(new[] { typeof(SampleController), typeof(UsersController), typeof(Pages) });
    }

    [TestMethod]
    public void Match_ExistingGetAction_ReturnsFoundRoute()
    {
        // Arrange
        RouteTable table = BuildSampleTable();

        // Act
        RouteMatch match = table.Match("GET", "/sample/index");

        // Assert
        Assert.AreEqual(RouteMatchKind.Found, match.Kind);
        Assert.AreEqual("Sample", match.Route!.ControllerName);
        Assert.AreEqual("Index", match.Route.Method.Name);
        Assert.AreEqual("GET", match.Route.HttpMethod);
        Assert.AreEqual(typeof(SampleController), match.Route.ControllerType);
    }

    [TestMethod]
    [DataRow("/SAMPLE/INDEX")]
    [DataRow("/Sample/Index")]
    [DataRow("/sample/index/")]
    public void Match_PathCase_IsIgnored(string path)
    {
        // Act
        RouteMatch match = BuildSampleTable().Match("GET", path);

        // Assert
        Assert.AreEqual(RouteMatchKind.Found, match.Kind);
    }

    [TestMethod]
    public void Match_HttpMethodName_IsCaseInsensitive()
    {
        // Act
        RouteMatch match = BuildSampleTable().Match("get", "/sample/index");

        // Assert
        Assert.AreEqual(RouteMatchKind.Found, match.Kind);
    }

    [TestMethod]
    public void Match_SingleSegment_UsesIndexAction()
    {
        // Act
        RouteMatch match = BuildSampleTable().Match("GET", "/sample");

        // Assert
        Assert.AreEqual(RouteMatchKind.Found, match.Kind);
        Assert.AreEqual("Index", match.Route!.ActionName);
    }

    [TestMethod]
    public void Match_PostAttribute_AllowsOnlyPost()
    {
        // Arrange
        RouteTable table = BuildSampleTable();

        // Act
        RouteMatch post = table.Match("POST", "/sample/submit");
        RouteMatch get = table.Match("GET", "/sample/submit");

        // Assert
        Assert.AreEqual(RouteMatchKind.Found, post.Kind);
        Assert.AreEqual(RouteMatchKind.MethodNotAllowed, get.Kind);
        CollectionAssert.AreEqual(new[] { "POST" }, get.AllowedMethods.ToArray());
    }

    [TestMethod]
    public void Match_ActionWithGetAndPost_AcceptsBothMethods()
    {
        // Arrange
        RouteTable table = BuildSampleTable();

        // Act
        RouteMatch get = table.Match("GET", "/sample/both");
        RouteMatch post = table.Match("POST", "/sample/both");
        RouteMatch delete = table.Match("DELETE", "/sample/both");

        // Assert
        Assert.AreEqual(RouteMatchKind.Found, get.Kind);
        Assert.AreEqual(RouteMatchKind.Found, post.Kind);
        Assert.AreEqual(RouteMatchKind.MethodNotAllowed, delete.Kind);
        CollectionAssert.AreEqual(new[] { "GET", "POST" }, delete.AllowedMethods.ToArray());
    }

    [TestMethod]
    [DataRow("/")]
    [DataRow("")]
    [DataRow("/nope/index")]
    [DataRow("/sample/unknown")]
    [DataRow("/sample/index/extra")]
    [DataRow("/sample/notanaction")]
    public void Match_UnknownPath_ReturnsNotFound(string path)
    {
        // Act
        RouteMatch match = BuildSampleTable().Match("GET", path);

        // Assert
        Assert.AreEqual(RouteMatchKind.NotFound, match.Kind);
        Assert.IsNull(match.Route);
    }

    [TestMethod]
    public void FromTypes_ClassWithoutControllerAttribute_IsIgnored()
    {
        // Act
        RouteTable table = RouteTable.FromTypes(new[] { typeof(PlainClass) });

        // Assert
        Assert.AreEqual(0, table.Routes.Count);
    }

    [TestMethod]
    public void FromTypes_AbstractController_IsIgnored()
    {
        // Act
        RouteTable table = RouteTable.FromTypes(new[] { typeof(AbstractController) });

        // Assert
        Assert.AreEqual(0, table.Routes.Count);
    }

    [TestMethod]
    public void FromTypes_ControllerSuffix_IsRemovedFromRouteName()
    {
        // Act
        RouteMatch match = BuildSampleTable().Match("GET", "/users/list");

        // Assert
        Assert.AreEqual(RouteMatchKind.Found, match.Kind);
        Assert.AreEqual("Users", match.Route!.ControllerName);
    }

    [TestMethod]
    public void FromTypes_NameWithoutSuffix_IsUsedAsIs()
    {
        // Act
        RouteMatch match = BuildSampleTable().Match("GET", "/pages/index");

        // Assert
        Assert.AreEqual(RouteMatchKind.Found, match.Kind);
        Assert.AreEqual("Pages", match.Route!.ControllerName);
    }

    [TestMethod]
    public void FromTypes_ReturnTypes_AreClassified()
    {
        // Arrange
        RouteTable table = BuildSampleTable();

        // Act / Assert
        Assert.AreEqual(ActionReturnKind.Result, table.Match("GET", "/sample/index").Route!.ReturnKind);
        Assert.AreEqual(ActionReturnKind.AsyncResult, table.Match("GET", "/sample/async").Route!.ReturnKind);
        Assert.AreEqual(ActionReturnKind.Invalid, table.Match("GET", "/sample/wrongreturntype").Route!.ReturnKind);
    }

    [TestMethod]
    public void FromTypes_Parameters_AreDescribed()
    {
        // Arrange
        RouteTable table = BuildSampleTable();

        // Act
        RouteDescriptor add = table.Match("GET", "/sample/add").Route!;
        RouteDescriptor greet = table.Match("GET", "/sample/greet").Route!;
        RouteDescriptor withDefault = table.Match("GET", "/sample/withdefault").Route!;
        RouteDescriptor optional = table.Match("GET", "/sample/optional").Route!;
        RouteDescriptor cancelable = table.Match("GET", "/sample/cancelable").Route!;

        // Assert
        Assert.AreEqual(2, add.Parameters.Count);
        Assert.AreEqual("a", add.Parameters[0].Name);
        Assert.AreEqual(typeof(int), add.Parameters[0].Type);
        Assert.IsFalse(add.Parameters[0].IsOptional);

        Assert.IsFalse(greet.Parameters[0].IsOptional, "string name — обязательный");
        Assert.IsTrue(greet.Parameters[1].IsOptional, "string? title — необязательный");
        Assert.IsTrue(greet.Parameters[1].HasDefaultValue);

        Assert.IsTrue(withDefault.Parameters[0].HasDefaultValue);
        Assert.AreEqual(10, withDefault.Parameters[0].DefaultValue);

        Assert.IsTrue(optional.Parameters[0].IsOptional, "int? — необязательный");
        Assert.IsTrue(cancelable.Parameters[0].IsCancellationToken);
    }

    [TestMethod]
    public void FromTypes_SameRouteInTwoControllers_ThrowsInvalidOperationException()
    {
        // Act
        var ex = AssertEx.Throws<InvalidOperationException>(
            () => RouteTable.FromTypes(new[] { typeof(ConflictA.ConflictController), typeof(ConflictB.ConflictController) }));

        // Assert
        StringAssert.Contains(ex.Message, "Конфликт маршрутов");
    }

    [TestMethod]
    public void FromTypes_OverloadedActions_ThrowInvalidOperationException()
    {
        // Act / Assert
        AssertEx.Throws<InvalidOperationException>(() => RouteTable.FromTypes(new[] { typeof(OverloadController) }));
    }

    [TestMethod]
    public void FromTypes_NullTypes_ThrowsArgumentNullException()
    {
        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => RouteTable.FromTypes(null!));
    }

    [TestMethod]
    public void FromAssemblies_AssemblyWithoutControllers_ReturnsEmptyTable()
    {
        // Act
        RouteTable table = RouteTable.FromAssemblies(typeof(RouteTable).Assembly);

        // Assert
        Assert.AreEqual(0, table.Routes.Count);
    }

    [TestMethod]
    public void Match_NullArguments_ThrowArgumentNullException()
    {
        // Arrange
        RouteTable table = BuildSampleTable();

        // Act / Assert
        AssertEx.Throws<ArgumentNullException>(() => table.Match(null!, "/x"));
        AssertEx.Throws<ArgumentNullException>(() => table.Match("GET", null!));
    }
}
