using System.Net;
using MiniHttpServer.Framework.Results;


namespace MiniHttpServer.Framework.Controllers;

public abstract class BaseController
{
    protected HttpListenerContext Context { get; }

    protected BaseController(HttpListenerContext context)
    {
        Context = context;
    }

    protected IHttpResult Html(string html, HttpStatusCode status = HttpStatusCode.OK) => new HtmlResult(html, status);

    protected IHttpResult Json(object? data, HttpStatusCode status = HttpStatusCode.OK) => new JsonResult(data, status);

}
