using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.Routing;
using MiniHttpServer.Models;
using MiniHttpServer.ORM;
using MiniHttpServer.UnitTests.Fakes;

namespace MiniHttpServer.UnitTests.Controllers;

[TestClass]
public class UserControllerTests
{
    private FakeOrmContext _orm = null!;
    private UserController _controller = null!;
    private ServerSettings _settings = null!;

    [TestInitialize]
    public void Setup()
    {
        _orm = new FakeOrmContext();
        _settings = new ServerSettings { TemplatesDirectoryPath = TestPaths.TemplatesDirectory() };
        _controller = new UserController(_orm);
        _controller.Initialize(InMemoryHttpContext.Get("/user/list"), new ServiceContainer().AddSingleton(_settings));
    }

    private static async Task<InMemoryHttpResponse> Run(IHttpResult result)
    {
        var response = new InMemoryHttpResponse();
        await result.ExecuteAsync(response);
        return response;
    }

    private async Task Seed(string name = "Alex", string email = "a@x.com", int age = 30)
    {
        await _orm.InsertAsync("Users", new User { Name = name, Email = email, Age = age });
    }

    // ---------- List ----------

    [TestMethod]
    public async Task List_RendersUsersFromOrm()
    {
        await Seed("Alex");
        await Seed("Maria", "m@x.com", 25);

        InMemoryHttpResponse response = await Run(await _controller.List(CancellationToken.None));

        Assert.AreEqual(200, response.StatusCode);
        StringAssert.StartsWith(response.ContentType, "text/html");
        StringAssert.Contains(response.BodyText, "Alex");
        StringAssert.Contains(response.BodyText, "m@x.com");
        StringAssert.Contains(response.BodyText, "Список пользователей");
    }

    [TestMethod]
    public async Task List_EmptyTable_ShowsEmptyMessage()
    {
        InMemoryHttpResponse response = await Run(await _controller.List(CancellationToken.None));

        StringAssert.Contains(response.BodyText, "В таблице пока нет записей.");
        Assert.IsFalse(response.BodyText.Contains("<table>"));
    }

    [TestMethod]
    public async Task List_HtmlInUserData_IsEncoded()
    {
        await Seed("<script>alert(1)</script>");

        InMemoryHttpResponse response = await Run(await _controller.List(CancellationToken.None));

        Assert.IsFalse(response.BodyText.Contains("<script>alert(1)</script>"));
        StringAssert.Contains(response.BodyText, "&lt;script&gt;");
    }

    [TestMethod]
    public async Task List_PassesCancellationTokenToOrm()
    {
        using var cts = new CancellationTokenSource();

        await _controller.List(cts.Token);

        Assert.AreEqual(cts.Token, _orm.LastToken);
    }

    [TestMethod]
    public async Task List_OrmFailure_Propagates()
    {
        _orm.ToThrow = new OrmException("db down");

        await AssertEx.ThrowsAsync<OrmException>(() => _controller.List(CancellationToken.None));
    }

    // ---------- Details ----------

    [TestMethod]
    public async Task Details_Found_ReturnsJson()
    {
        await Seed("Alex");

        InMemoryHttpResponse response = await Run(await _controller.Details(1, CancellationToken.None));

        Assert.AreEqual(200, response.StatusCode);
        StringAssert.Contains(response.BodyText, "\"Name\":\"Alex\"");
    }

    [TestMethod]
    public async Task Details_Missing_Returns404()
    {
        InMemoryHttpResponse response = await Run(await _controller.Details(42, CancellationToken.None));

        Assert.AreEqual(404, response.StatusCode);
    }

    // ---------- Add ----------

    [TestMethod]
    public async Task Add_Valid_InsertsAndRedirectsToList()
    {
        InMemoryHttpResponse response = await Run(await _controller.Add("  Ivan ", " i@x.com ", 40, CancellationToken.None));

        Assert.AreEqual(302, response.StatusCode);
        Assert.AreEqual("/user/list", response.Headers["Location"]);
        User saved = (await _orm.GetAllAsync<User>("Users")).Single();
        Assert.AreEqual("Ivan", saved.Name);
        Assert.AreEqual("i@x.com", saved.Email);
    }

    [TestMethod]
    public async Task Add_WithPathBase_RedirectIncludesBase()
    {
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/user/add", "x=1");
        ((InMemoryHttpRequest)context.Request).PathBase = "/connection";
        var controller = new UserController(_orm);
        controller.Initialize(context, new ServiceContainer().AddSingleton(_settings));

        InMemoryHttpResponse response = await Run(await controller.Add("Ivan", "i@x.com", 40, CancellationToken.None));

        Assert.AreEqual("/connection/user/list", response.Headers["Location"]);
    }

    [DataTestMethod]
    [DataRow("", "a@x.com", 20)]
    [DataRow("  ", "a@x.com", 20)]
    [DataRow("Alex", "", 20)]
    [DataRow("Alex", "not-an-email", 20)]
    [DataRow("Alex", "a@x.com", -1)]
    [DataRow("Alex", "a@x.com", 151)]
    public async Task Add_Invalid_Returns400AndDoesNotTouchDatabase(string name, string email, int age)
    {
        InMemoryHttpResponse response = await Run(await _controller.Add(name, email, age, CancellationToken.None));

        Assert.AreEqual(400, response.StatusCode);
        Assert.AreEqual(0, _orm.Calls.Count);
    }

    // ---------- Update ----------

    [TestMethod]
    public async Task Update_Existing_ChangesRowAndRedirects()
    {
        await Seed("Alex");

        InMemoryHttpResponse response = await Run(await _controller.Update(1, "Alexey", "new@x.com", 31, CancellationToken.None));

        Assert.AreEqual(302, response.StatusCode);
        User updated = (await _orm.GetByIdAsync<User>("Users", 1))!;
        Assert.AreEqual("Alexey", updated.Name);
        Assert.AreEqual(31, updated.Age);
    }

    [TestMethod]
    public async Task Update_Missing_Returns404()
    {
        InMemoryHttpResponse response = await Run(await _controller.Update(999, "A", "a@x.com", 1, CancellationToken.None));

        Assert.AreEqual(404, response.StatusCode);
    }

    [TestMethod]
    public async Task Update_Invalid_Returns400()
    {
        await Seed();

        InMemoryHttpResponse response = await Run(await _controller.Update(1, "", "a@x.com", 1, CancellationToken.None));

        Assert.AreEqual(400, response.StatusCode);
        Assert.AreEqual("Alex", (await _orm.GetByIdAsync<User>("Users", 1))!.Name);
    }

    // ---------- Delete ----------

    [TestMethod]
    public async Task Delete_Existing_RemovesRowAndRedirects()
    {
        await Seed();

        InMemoryHttpResponse response = await Run(await _controller.Delete(1, CancellationToken.None));

        Assert.AreEqual(302, response.StatusCode);
        Assert.AreEqual(0, (await _orm.GetAllAsync<User>("Users")).Count);
    }

    [TestMethod]
    public async Task Delete_Missing_Returns404()
    {
        InMemoryHttpResponse response = await Run(await _controller.Delete(5, CancellationToken.None));

        Assert.AreEqual(404, response.StatusCode);
    }

    // ---------- Без ORM ----------

    [TestMethod]
    public async Task WithoutOrm_ProfileStillWorks_ButDatabaseActionsFail()
    {
        var controller = new UserController();
        controller.Initialize(InMemoryHttpContext.Get("/user/profile"), new ServiceContainer().AddSingleton(_settings));

        InMemoryHttpResponse profile = await Run(controller.Profile());

        Assert.AreEqual(200, profile.StatusCode);
        await AssertEx.ThrowsAsync<InvalidOperationException>(() => controller.List(CancellationToken.None));
    }

    [TestMethod]
    public void Constructor_NullOrm_Throws()
    {
        AssertEx.Throws<ArgumentNullException>(() => new UserController(null!));
    }

    // ---------- Через весь конвейер: маршрут → привязка параметров → контроллер ----------

    private ControllersHandler Pipeline(IOrmContext orm)
    {
        var services = new ServiceContainer()
            .AddSingleton(orm)
            .AddSingleton(_settings);
        RouteTable routes = RouteTable.FromAssemblies(typeof(UserController).Assembly);
        return new ControllersHandler(routes, services);
    }

    [TestMethod]
    public async Task Pipeline_FormPost_AddsUserAndRedirects()
    {
        InMemoryHttpContext context = InMemoryHttpContext.PostForm("/user/add", "name=%D0%98%D0%B2%D0%B0%D0%BD&email=i%40x.com&age=33");

        await Pipeline(_orm).HandleAsync(context);

        Assert.AreEqual(302, context.MemoryResponse.StatusCode);
        User saved = (await _orm.GetAllAsync<User>("Users")).Single();
        Assert.AreEqual("Иван", saved.Name);
        Assert.AreEqual(33, saved.Age);
    }

    [TestMethod]
    public async Task Pipeline_List_ReturnsPage()
    {
        await Seed("Pipeline");
        InMemoryHttpContext context = InMemoryHttpContext.Get("/user/list");

        await Pipeline(_orm).HandleAsync(context);

        Assert.AreEqual(200, context.MemoryResponse.StatusCode);
        StringAssert.Contains(context.MemoryResponse.BodyText, "Pipeline");
    }

    [TestMethod]
    public async Task Pipeline_OrmFailure_Returns500_AndDoesNotLeakDetails()
    {
        _orm.ToThrow = new OrmException("password=secret host=db");
        InMemoryHttpContext context = InMemoryHttpContext.Get("/user/list");

        await Pipeline(_orm).HandleAsync(context);

        Assert.AreEqual(500, context.MemoryResponse.StatusCode);
        Assert.IsFalse(context.MemoryResponse.BodyText.Contains("secret"));
    }

    [TestMethod]
    public async Task Pipeline_GetOnPostRoute_Returns405()
    {
        InMemoryHttpContext context = InMemoryHttpContext.Get("/user/delete");

        await Pipeline(_orm).HandleAsync(context);

        Assert.AreEqual(405, context.MemoryResponse.StatusCode);
    }
}
