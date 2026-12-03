using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Models;
using MiniHttpServer.ORM;

namespace MiniHttpServer.Controllers;

/// <summary>
/// Вторая модель (товары): те же методы ORM работают с другой таблицей и другим классом без изменений
/// в самой ORM. Ответы — JSON, чтобы проверять API браузером, curl или Postman.
/// </summary>
[Controller]
public class ProductController : BaseController
{
    private const string ProductsTable = "Products";

    private readonly IOrmContext _orm;

    public ProductController(IOrmContext orm)
    {
        _orm = orm ?? throw new ArgumentNullException(nameof(orm));
    }

    /// <summary>GET /product/list — все товары.</summary>
    [Get]
    public async Task<IHttpResult> List(CancellationToken cancellationToken)
    {
        IReadOnlyList<Product> products = await _orm.GetAllAsync<Product>(ProductsTable, cancellationToken).ConfigureAwait(false);
        return Json(products);
    }

    /// <summary>GET /product/details?id=1 — один товар (или 404).</summary>
    [Get]
    public async Task<IHttpResult> Details(int id, CancellationToken cancellationToken)
    {
        Product? product = await _orm.GetByIdAsync<Product>(ProductsTable, id, cancellationToken).ConfigureAwait(false);
        return product == null ? Failure("Товар не найден", 404) : Json(product);
    }

    /// <summary>POST /product/add (name, price) — добавляет товар.</summary>
    [Post]
    public async Task<IHttpResult> Add(string name, decimal price, CancellationToken cancellationToken)
    {
        string? error = ProductValidator.Validate(name, price);
        if (error != null)
        {
            return Failure(error, 400);
        }

        await _orm.InsertAsync(ProductsTable, new Product { Name = name.Trim(), Price = price }, cancellationToken).ConfigureAwait(false);
        return Json(new { success = true }, 201);
    }

    /// <summary>POST /product/update (id, name, price) — изменяет товар.</summary>
    [Post]
    public async Task<IHttpResult> Update(int id, string name, decimal price, CancellationToken cancellationToken)
    {
        string? error = ProductValidator.Validate(name, price);
        if (error != null)
        {
            return Failure(error, 400);
        }

        int affected = await _orm.UpdateAsync(ProductsTable, id, new Product { Name = name.Trim(), Price = price }, cancellationToken).ConfigureAwait(false);
        return affected == 0 ? Failure("Товар не найден", 404) : Json(new { success = true });
    }

    /// <summary>POST /product/delete (id) — удаляет товар.</summary>
    [Post]
    public async Task<IHttpResult> Delete(int id, CancellationToken cancellationToken)
    {
        int affected = await _orm.DeleteAsync(ProductsTable, id, cancellationToken).ConfigureAwait(false);
        return affected == 0 ? Failure("Товар не найден", 404) : Json(new { success = true });
    }

    private IHttpResult Failure(string message, int status) => Json(new { success = false, message }, status);
}
