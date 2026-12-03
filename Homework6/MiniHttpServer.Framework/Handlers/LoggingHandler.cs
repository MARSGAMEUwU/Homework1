using System.Net;

namespace MiniHttpServer.Framework.Handlers;

public class LoggingHandler : RequestHandler
{
    public override Task HandleAsync(HttpListenerContext context)
    {
        Console.WriteLine($"Получен запрос {context.Request.HttpMethod} -> {context.Request.Url?.AbsolutePath}");
        return HandleNextAsync(context);
    }
}
