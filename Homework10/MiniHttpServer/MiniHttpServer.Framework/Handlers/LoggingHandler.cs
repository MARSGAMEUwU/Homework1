using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Logging;

namespace MiniHttpServer.Framework.Handlers;

/// <summary>Пишет в журнал HTTP-метод и путь каждого запроса и передаёт запрос дальше, не меняя ответ.</summary>
public sealed class LoggingHandler : RequestHandler
{
    private readonly IServerLogger _logger;

    public LoggingHandler(IServerLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override Task HandleAsync(IHttpContext context, CancellationToken cancellationToken = default)
    {
        _logger.Info($"Получен запрос: {context.Request.HttpMethod} {context.Request.RawUrl}");
        return HandleNextAsync(context, cancellationToken);
    }
}
