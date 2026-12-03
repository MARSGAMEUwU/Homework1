using System.Net;
using System.Text;

namespace MiniHttpServer.Framework.Results;

public sealed class HtmlResult(string html, HttpStatusCode status = HttpStatusCode.OK) : IHttpResult
{
    public Task ExecuteAsync(HttpListenerResponse response, CancellationToken cancellationToken = default)
    {
        byte[] content = Encoding.UTF8.GetBytes(html);
        return ResultWriter.WriteAsync(response, status, "text/html; charset=utf-8", content, cancellationToken);
    }
}
