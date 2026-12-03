using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Handlers;

namespace MiniHttpServer.Framework.UnitTests.Fakes;

/// <summary>Выбрасывает исключение для пути /boom, остальные запросы передаёт дальше.</summary>
public sealed class ThrowingHandler : RequestHandler
{
    public override Task HandleAsync(IHttpContext context, CancellationToken cancellationToken = default)
    {
        if (context.Request.Path == "/boom")
        {
            throw new InvalidOperationException("boom");
        }

        return HandleNextAsync(context, cancellationToken);
    }
}
