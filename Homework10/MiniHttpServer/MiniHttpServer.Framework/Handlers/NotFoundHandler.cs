using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Handlers;

/// <summary>Последнее звено цепочки: отвечает 404 Not Found на всё, что не обработали предыдущие обработчики.</summary>
public sealed class NotFoundHandler : RequestHandler
{
    private const string Page = """
        <!DOCTYPE html>
        <html lang="ru">
        <head>
            <meta charset="UTF-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>404 — Не найдено</title>
            <style>
                body { font-family: system-ui, sans-serif; text-align: center; margin: 15vh 1rem; color: #222; }
                h1 { font-size: 4rem; margin: 0; }
                p { color: #666; }
            </style>
        </head>
        <body>
            <h1>404</h1>
            <p>Запрашиваемый ресурс не найден.</p>
        </body>
        </html>
        """;

    public override Task HandleAsync(IHttpContext context, CancellationToken cancellationToken = default)
    {
        // Запрос дальше не передаётся: это конец цепочки.
        return ExecuteResultAsync(context, new HtmlResult(Page, 404), cancellationToken);
    }
}
