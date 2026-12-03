using System.Net;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.Results;

public sealed class PageResult(string templatePath, object dataModel, IHtmlTemplateRenderer renderer) : IHttpResult
{
    public Task ExecuteAsync(HttpListenerResponse response, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string path = Path.Combine(AppContext.BaseDirectory, "Templates", templatePath);
        string html = renderer.RenderFromFile(path, dataModel);
        return new HtmlResult(html).ExecuteAsync(response, cancellationToken);
    }
}
