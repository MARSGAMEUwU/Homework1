using MiniHttpServer.Framework.Context;

namespace MiniHttpServer.Framework.Results;

/// <summary>
/// Результат действия контроллера: знает, как превратить себя в HTTP-ответ.
/// Новые форматы ответов добавляются новыми реализациями без изменения маршрутизации (принцип Open/Closed).
/// </summary>
public interface IHttpResult
{
    /// <summary>
    /// Устанавливает статус и заголовки, записывает тело в <see cref="IHttpResponse.OutputStream"/>.
    /// Ответ при этом не закрывается — это делает вызывающий обработчик.
    /// </summary>
    Task ExecuteAsync(IHttpResponse response, CancellationToken cancellationToken = default);
}
