using System.Net;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Controllers;

[Controller]
public class TestController(HttpListenerContext context) : BaseController(context)
{
    [Get]
    public IHttpResult RequestInfo()
    {
        var request = Context.Request;
        return Json(new
        {
            method = request.HttpMethod,
            path = request.Url!.AbsolutePath,
            userAgent = request.UserAgent
        });
    }

    [Get]
    public IHttpResult Index()
    {
        return Html("<h1>Hello World!</h1>");
    }

    [Get]
    public IHttpResult Info()
    {
        return Json(new
        {
            Name = "Student",
            Course = "ORIS"
        });
    }

    [Get]
    public IHttpResult Hello()
    {
        return Html("Hello World!");
    }

    [Get]
    [Post]
    public IHttpResult Details(int id, string name)
    {
        return Json(new { Id = id, Name = name });
    }

    [Post]
    public IHttpResult Submit()
    {
        return Html("POST request processed");
    }
}
