using System.Net;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.HtmlTemplating;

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

    protected IHttpResult Page(string templatePath, object dataModel) =>
        new PageResult(templatePath, dataModel, new HtmlTemplateRenderer());
}
