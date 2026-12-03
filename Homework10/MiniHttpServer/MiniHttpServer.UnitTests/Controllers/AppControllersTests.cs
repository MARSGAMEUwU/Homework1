using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.Routing;

namespace MiniHttpServer.UnitTests.Controllers;

[TestClass]
public class AppControllersTests
{
    private static async Task<InMemoryHttpResponse> Run<T>(Func<T, IHttpResult> action, InMemoryHttpContext context)
        where T : Framework.Controllers.BaseController, new()
    {
        var controller = new T();
        controller.Initialize(context);
        var response = new InMemoryHttpResponse();
        await action(controller).ExecuteAsync(response);
        return response;
    }

    [TestMethod]
    public async Task TestController_Index_ReturnsHtml()
    {
        var r = await Run<TestController>(c => c.Index(), InMemoryHttpContext.Get("/test/index"));

        Assert.AreEqual("text/html; charset=utf-8", r.ContentType);
        StringAssert.Contains(r.BodyText, "Hello from controller!");
    }

    [TestMethod]
    public async Task TestController_Info_ReturnsJson()
    {
        var r = await Run<TestController>(c => c.Info(), InMemoryHttpContext.Get("/test/info"));

        StringAssert.Contains(r.BodyText, "\"Success\":true");
    }

    [TestMethod]
    public async Task TestController_Details_ReturnsPlainTextWithoutInterpretingMarkup()
    {
        var r = await Run<TestController>(c => c.Details(15, "<b>Alex</b>"), InMemoryHttpContext.Get("/test/details"));

        Assert.AreEqual("ID: 15, Name: <b>Alex</b>", r.BodyText);
        StringAssert.StartsWith(r.ContentType, "text/plain");
    }

    [TestMethod]
    public async Task TestController_Echo_NullMessage_BecomesEmptyString()
    {
        var r = await Run<TestController>(c => c.Echo("n", null), InMemoryHttpContext.PostForm("/test/echo", "name=n"));

        Assert.AreEqual("{\"name\":\"n\",\"message\":\"\"}", r.BodyText);
    }

    [TestMethod]
    public async Task TestController_RequestInfo_UsesCurrentContext()
    {
        InMemoryHttpContext context = InMemoryHttpContext.Get("/test/requestinfo");
        ((InMemoryHttpRequest)context.Request).SetRequestHeader("User-Agent", "unit-test");

        var r = await Run<TestController>(c => c.RequestInfo(), context);

        StringAssert.Contains(r.BodyText, "\"path\":\"/test/requestinfo\"");
        StringAssert.Contains(r.BodyText, "unit-test");
    }

    [TestMethod]
    public void RouteTable_AppAssembly_ContainsAllDemoRoutes()
    {
        RouteTable routes = RouteTable.FromAssemblies(typeof(TestController).Assembly);

        foreach ((string method, string path) in new[]
        {
            ("GET", "/test"), ("GET", "/test/hello"), ("GET", "/test/info"), ("GET", "/test/details"),
            ("POST", "/test/submit"), ("POST", "/test/echo"), ("GET", "/test/requestinfo"),
            ("POST", "/auth/sendemail"), ("GET", "/user/profile"), ("GET", "/user/list"),
            ("GET", "/user/details"), ("POST", "/user/add"), ("POST", "/user/update"), ("POST", "/user/delete"),
            ("GET", "/product/list"), ("GET", "/product/details"),
            ("POST", "/product/add"), ("POST", "/product/update"), ("POST", "/product/delete"),
            ("POST", "/auth/login"), ("POST", "/auth/logout"),
            ("GET", "/cookie/set"), ("GET", "/cookie/get"), ("GET", "/cookie/delete")
        })
        {
            Assert.AreEqual(RouteMatchKind.Found, routes.Match(method, path).Kind, $"{method} {path}");
        }
    }

    [TestMethod]
    public void RouteTable_AuthSendEmail_RejectsGet()
    {
        RouteTable routes = RouteTable.FromAssemblies(typeof(TestController).Assembly);

        Assert.AreEqual(RouteMatchKind.MethodNotAllowed, routes.Match("GET", "/auth/sendemail").Kind);
    }
}
