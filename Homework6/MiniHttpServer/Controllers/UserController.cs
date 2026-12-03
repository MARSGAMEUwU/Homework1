using System.Net;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Controllers;

[Controller]
public class UserController(HttpListenerContext context) : BaseController(context)
{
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
