using System.Net;

namespace MiniHttpServer.Framework.Handlers;

public abstract class RequestHandler
{
    protected RequestHandler? Next { get; private set; }

    public void SetNext(RequestHandler next)
    {
        Next = next;
    }

    public abstract Task HandleAsync(HttpListenerContext context);

    protected Task HandleNextAsync(HttpListenerContext context)
    {
        return Next?.HandleAsync(context) ?? Task.CompletedTask;
    }
}
