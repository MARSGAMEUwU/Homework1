using System.Net;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Models;
using MiniHttpServer.ORM;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Controllers;

[Controller]
public class UserController(HttpListenerContext context) : BaseController(context)
{
    [Get]
    public async Task<IHttpResult> List()
    {
        IOrmContext orm = new OrmContext(ConfigurationManager.Instance.Settings.ConnectionString);
        IReadOnlyList<User> users = await orm.GetAllAsync<User>("Users");
        return Page("User/List.html", new { Users = users.OrderBy(user => user.Id) });
    }

    [Get]
    public IHttpResult Profile()
    {
        var user = new
        {
            Name = "Alex",
            Age = 20,
            Email = "alex@example.com",
            IsActive = true,
            Courses = new[]
            {
                new { Name = "ОРИС", Semester = 2 },
                new { Name = "Основы программирования", Semester = 1 }
            }
        };

        return Page("User/Profile.html", user);
    }
}
