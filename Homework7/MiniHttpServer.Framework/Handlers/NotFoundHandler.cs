using System.Net;
using System.Text;

namespace MiniHttpServer.Framework.Handlers;

public class NotFoundHandler : RequestHandler
{
    public override Task HandleAsync(HttpListenerContext context)
    {
        byte[] body = Encoding.UTF8.GetBytes("Запрашиваемый ресурс не найден.");
        HttpListenerResponse response = context.Response;
        response.Headers[HttpResponseHeader.Server] = "MiniHttpServer";
        response.StatusCode = (int)HttpStatusCode.NotFound;
        response.ContentType = "text/plain; charset=utf-8";
        response.ContentLength64 = body.Length;
        response.Close(body, true);
        return Task.CompletedTask;
    }
}
