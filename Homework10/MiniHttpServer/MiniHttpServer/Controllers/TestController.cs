using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Controllers;

/// <summary>Учебный контроллер для проверки маршрутизации, параметров и результатов.</summary>
[Controller]
public class TestController : BaseController
{
    [Get]
    public IHttpResult Index()
    {
        return Html("<h1>Hello from controller!</h1>");
    }

    [Get]
    public IHttpResult Hello()
    {
        return Text("Hello World!");
    }

    [Get]
    public IHttpResult Info()
    {
        return Json(new
        {
            Id = 1,
            Message = "Hello World!",
            Success = true
        });
    }

    /// <summary>GET /test/details?id=15&amp;name=Alex</summary>
    [Get]
    public IHttpResult Details(int id, string name)
    {
        // Text, а не Html: пользовательское имя не должно интерпретироваться как разметка.
        return Text($"ID: {id}, Name: {name}");
    }

    [Post]
    public IHttpResult Submit()
    {
        return Text("POST request processed");
    }

    /// <summary>POST /test/echo (поля формы name и message)</summary>
    [Post]
    public IHttpResult Echo(string name, string? message)
    {
        return Json(new { name, message = message ?? string.Empty });
    }

    /// <summary>GET /test/requestinfo — сведения о текущем запросе из контекста.</summary>
    [Get]
    public IHttpResult RequestInfo()
    {
        return Json(new
        {
            method = Context.Request.HttpMethod,
            path = Context.Request.Path,
            userAgent = Context.Request.GetHeader("User-Agent") ?? string.Empty
        });
    }
}
