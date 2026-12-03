using System.Net;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Handlers;

/// <summary>
/// Звено цепочки обязанностей (Chain of Responsibility). Обработчик либо полностью обрабатывает запрос,
/// либо передаёт его следующему обработчику через <see cref="HandleNextAsync"/>.
/// </summary>
public abstract class RequestHandler
{
    /// <summary>Следующий обработчик цепочки (null, если звено последнее).</summary>
    protected RequestHandler? Next { get; private set; }

    /// <summary>
    /// Задаёт следующий обработчик. Возвращает его же, поэтому цепочку можно строить так:
    /// <c>a.SetNext(b).SetNext(c)</c>.
    /// </summary>
    public RequestHandler SetNext(RequestHandler next)
    {
        ArgumentNullException.ThrowIfNull(next);

        if (ReferenceEquals(next, this))
        {
            throw new ArgumentException("Обработчик не может быть следующим для самого себя.", nameof(next));
        }

        Next = next;
        return next;
    }

    /// <summary>Обрабатывает запрос, представленный классическим <see cref="HttpListenerContext"/>.</summary>
    public Task HandleAsync(HttpListenerContext context, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        return HandleAsync(new HttpListenerContextAdapter(context), cancellationToken);
    }

    /// <summary>Обрабатывает запрос или передаёт его дальше.</summary>
    public abstract Task HandleAsync(IHttpContext context, CancellationToken cancellationToken = default);

    /// <summary>Передаёт запрос следующему обработчику, если он есть.</summary>
    protected Task HandleNextAsync(IHttpContext context, CancellationToken cancellationToken)
    {
        return Next == null ? Task.CompletedTask : Next.HandleAsync(context, cancellationToken);
    }

    /// <summary>
    /// Выполняет результат и завершает ответ. Ответ закрывается только при успехе:
    /// если результат не смог сформироваться, сервер ещё сможет отправить страницу ошибки 500.
    /// </summary>
    protected static async Task ExecuteResultAsync(IHttpContext context, IHttpResult result, CancellationToken cancellationToken)
    {
        await result.ExecuteAsync(context.Response, cancellationToken).ConfigureAwait(false);
        context.Response.Close();
    }
}
