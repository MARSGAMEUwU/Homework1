using System.Net;
using System.Text.Json;

namespace MiniHttpServer.Framework.Results;

public sealed class JsonResult(object? data, HttpStatusCode status = HttpStatusCode.OK) : IHttpResult
{
    public Task ExecuteAsync(HttpListenerResponse response, CancellationToken cancellationToken = default)
    {
        byte[] content = JsonSerializer.SerializeToUtf8Bytes(data);
        return ResultWriter.WriteAsync(response, status, "application/json; charset=utf-8", content, cancellationToken);
    }
}
