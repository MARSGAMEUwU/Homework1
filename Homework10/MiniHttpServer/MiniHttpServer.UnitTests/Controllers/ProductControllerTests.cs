using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Models;
using MiniHttpServer.ORM;
using MiniHttpServer.UnitTests.Fakes;

namespace MiniHttpServer.UnitTests.Controllers;

[TestClass]
public class ProductControllerTests
{
    private FakeOrmContext _orm = null!;
    private ProductController _controller = null!;

    [TestInitialize]
    public void Setup()
    {
        _orm = new FakeOrmContext();
        _controller = new ProductController(_orm);
        _controller.Initialize(InMemoryHttpContext.Get("/product/list"));
    }

    private static async Task<InMemoryHttpResponse> Run(IHttpResult result)
    {
        var response = new InMemoryHttpResponse();
        await result.ExecuteAsync(response);
        return response;
    }

    [TestMethod]
    public async Task Add_Valid_Returns201_AndStoresProduct()
    {
        InMemoryHttpResponse response = await Run(await _controller.Add(" Mouse ", 9.99m, CancellationToken.None));

        Assert.AreEqual(201, response.StatusCode);
        StringAssert.Contains(response.BodyText, "\"success\":true");
        Product saved = (await _orm.GetAllAsync<Product>("Products")).Single();
        Assert.AreEqual("Mouse", saved.Name);
        Assert.AreEqual(9.99m, saved.Price);
    }

    [DataTestMethod]
    [DataRow("", 1)]
    [DataRow("Item", -1)]
    public async Task Add_Invalid_Returns400(string name, int price)
    {
        InMemoryHttpResponse response = await Run(await _controller.Add(name, price, CancellationToken.None));

        Assert.AreEqual(400, response.StatusCode);
        StringAssert.Contains(response.BodyText, "\"success\":false");
        Assert.AreEqual(0, _orm.Calls.Count);
    }

    [TestMethod]
    public async Task List_ReturnsJsonArray()
    {
        await _orm.InsertAsync("Products", new Product { Name = "Mouse", Price = 5 });

        InMemoryHttpResponse response = await Run(await _controller.List(CancellationToken.None));

        StringAssert.Contains(response.BodyText, "\"Name\":\"Mouse\"");
        StringAssert.StartsWith(response.BodyText, "[");
    }

    [TestMethod]
    public async Task Details_Missing_Returns404Json()
    {
        InMemoryHttpResponse response = await Run(await _controller.Details(5, CancellationToken.None));

        Assert.AreEqual(404, response.StatusCode);
        StringAssert.Contains(response.BodyText, "\"success\":false");
    }

    [TestMethod]
    public async Task Update_Existing_ChangesPrice()
    {
        await _orm.InsertAsync("Products", new Product { Name = "Mouse", Price = 5 });

        InMemoryHttpResponse response = await Run(await _controller.Update(1, "Mouse", 7.5m, CancellationToken.None));

        Assert.AreEqual(200, response.StatusCode);
        Assert.AreEqual(7.5m, (await _orm.GetByIdAsync<Product>("Products", 1))!.Price);
    }

    [TestMethod]
    public async Task Update_Missing_Returns404()
    {
        InMemoryHttpResponse response = await Run(await _controller.Update(77, "x", 1, CancellationToken.None));

        Assert.AreEqual(404, response.StatusCode);
    }

    [TestMethod]
    public async Task Delete_ExistingThenMissing()
    {
        await _orm.InsertAsync("Products", new Product { Name = "Mouse", Price = 5 });

        Assert.AreEqual(200, (await Run(await _controller.Delete(1, CancellationToken.None))).StatusCode);
        Assert.AreEqual(404, (await Run(await _controller.Delete(1, CancellationToken.None))).StatusCode);
    }

    [TestMethod]
    public void Constructor_NullOrm_Throws()
    {
        AssertEx.Throws<ArgumentNullException>(() => new ProductController(null!));
    }
}
