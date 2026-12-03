using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Handlers;

namespace MiniHttpServer.Framework.UnitTests.Fakes;

/// <summary>
/// Обработчик для проверки цепочки: записывает своё имя в общий журнал и либо завершает запрос
/// (статус <see cref="StatusCodeWhenHandled"/>), либо передаёт его дальше.
/// </summary>
public sealed class RecordingHandler : RequestHandler
{
    private readonly List<string> _log;

    public RecordingHandler(string name, List<string>? log = null, bool handles = false)
    {
        Name = name;
        _log = log ?? new List<string>();
        Handles = handles;
    }

    public string Name { get; }

    public bool Handles { get; }

    public int StatusCodeWhenHandled { get; set; } = 418;

    public int Calls { get; private set; }

    public override Task HandleAsync(IHttpContext context, CancellationToken cancellationToken = default)
    {
        Calls++;
        _log.Add(Name);

        if (Handles)
        {
            context.Response.StatusCode = StatusCodeWhenHandled;
            context.Response.Close();
            return Task.CompletedTask;
        }

        return HandleNextAsync(context, cancellationToken);
    }
}
