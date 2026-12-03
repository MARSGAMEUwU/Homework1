namespace MiniHttpServer.Framework.Authentication;

/// <summary>
/// Определяет контракт для управления пользовательскими сеансами.
/// Реализация должна быть потокобезопасной: один экземпляр обслуживает все запросы.
/// </summary>
public interface IUserSessionService
{
    /// <summary>Создаёт новый сеанс пользователя.</summary>
    /// <param name="userId">Идентификатор пользователя.</param>
    /// <returns>Уникальный идентификатор созданного сеанса.</returns>
    string CreateSession(int userId);

    /// <summary>Получает идентификатор пользователя по действующему сеансу.</summary>
    /// <param name="sessionId">Идентификатор сеанса.</param>
    /// <returns>Идентификатор пользователя или null, если сеанс отсутствует либо истёк.</returns>
    int? GetUserId(string? sessionId);

    /// <summary>Завершает пользовательский сеанс. Неизвестный идентификатор игнорируется.</summary>
    /// <param name="sessionId">Идентификатор сеанса.</param>
    void RemoveSession(string? sessionId);
}
