using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Models;
using MiniHttpServer.ORM;

namespace MiniHttpServer.Controllers;

/// <summary>
/// Пользователи: данные берутся из таблицы users через <see cref="IOrmContext"/>
/// и показываются HTML-шаблоном. Контроллер не знает ни про SQL, ни про Npgsql.
/// </summary>
[Controller]
public class UserController : BaseController
{
    private const string UsersTable = "Users";
    private const string ListPath = "/user/list";

    private readonly IOrmContext? _orm;

    /// <summary>Конструктор по умолчанию нужен действию Profile, которому база данных не требуется.</summary>
    public UserController()
    {
    }

    /// <summary>Основной конструктор: <see cref="IOrmContext"/> подставляет контейнер зависимостей.</summary>
    public UserController(IOrmContext orm)
    {
        _orm = orm ?? throw new ArgumentNullException(nameof(orm));
    }

    private IOrmContext Orm =>
        _orm ?? throw new InvalidOperationException("Контроллер создан без IOrmContext: зарегистрируйте его в контейнере.");

    /// <summary>GET /user/profile — личный кабинет: только для вошедшего пользователя (иначе 401).</summary>
    [Get]
    [Authorize]
    public IHttpResult Profile()
    {
        var user = new
        {
            Name = "Alex",
            Age = 20,
            Email = "alex@example.com",
            IsActive = true,
            Skills = new[] { "C#", "HTTP", "Reflection", "<b>Unit tests</b>" }
        };

        return Page("User/Profile.html", user);
    }

    /// <summary>GET /user/list — все пользователи из базы данных.</summary>
    [Get]
    public async Task<IHttpResult> List(CancellationToken cancellationToken)
    {
        IReadOnlyList<User> users = await Orm.GetAllAsync<User>(UsersTable, cancellationToken).ConfigureAwait(false);

        return Page("User/List.html", new
        {
            Title = "Список пользователей",
            Users = users
        });
    }

    /// <summary>GET /user/details?id=1 — один пользователь в JSON (или 404).</summary>
    [Get]
    public async Task<IHttpResult> Details(int id, CancellationToken cancellationToken)
    {
        User? user = await Orm.GetByIdAsync<User>(UsersTable, id, cancellationToken).ConfigureAwait(false);
        return user == null ? Text("404 Not Found: пользователь не найден.", 404) : Json(user);
    }

    /// <summary>POST /user/add (name, email, age) — добавляет пользователя и возвращает на список.</summary>
    [Post]
    public async Task<IHttpResult> Add(string name, string email, int age, CancellationToken cancellationToken)
    {
        string? error = UserValidator.Validate(name, email, age);
        if (error != null)
        {
            return Text("400 Bad Request: " + error, 400);
        }

        var user = new User { Name = name.Trim(), Email = email.Trim(), Age = age };
        await Orm.InsertAsync(UsersTable, user, cancellationToken).ConfigureAwait(false);
        return BackToList();
    }

    /// <summary>POST /user/update (id, name, email, age) — изменяет пользователя.</summary>
    [Post]
    public async Task<IHttpResult> Update(int id, string name, string email, int age, CancellationToken cancellationToken)
    {
        string? error = UserValidator.Validate(name, email, age);
        if (error != null)
        {
            return Text("400 Bad Request: " + error, 400);
        }

        var user = new User { Name = name.Trim(), Email = email.Trim(), Age = age };
        int affected = await Orm.UpdateAsync(UsersTable, id, user, cancellationToken).ConfigureAwait(false);
        return affected == 0 ? Text("404 Not Found: пользователь не найден.", 404) : BackToList();
    }

    /// <summary>POST /user/delete (id) — удаляет пользователя.</summary>
    [Post]
    public async Task<IHttpResult> Delete(int id, CancellationToken cancellationToken)
    {
        int affected = await Orm.DeleteAsync(UsersTable, id, cancellationToken).ConfigureAwait(false);
        return affected == 0 ? Text("404 Not Found: пользователь не найден.", 404) : BackToList();
    }

    // Базовый путь сайта (если сервер работает по адресу вида /connection/) учитывается в адресе возврата.
    private IHttpResult BackToList() => Redirect(Context.Request.PathBase + ListPath);
}
