using System.Reflection;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Context;

namespace MiniHttpServer.Framework.Authentication;

/// <summary>
/// Правила доступа к действиям контроллеров: нужен ли вход и есть ли он у текущего запроса.
/// Вынесено из <c>ControllersHandler</c>, чтобы правила проверялись отдельными тестами.
/// </summary>
public static class AuthorizationPolicy
{
    /// <summary>Имя Cookie с идентификатором сеанса.</summary>
    public const string SessionCookieName = "sessionId";

    /// <summary>
    /// Требует ли действие аутентификации: атрибут <see cref="AuthorizeAttribute"/> на методе
    /// или на классе контроллера (включая базовые классы).
    /// </summary>
    public static bool IsRequired(Type controllerType, MethodInfo method)
    {
        ArgumentNullException.ThrowIfNull(controllerType);
        ArgumentNullException.ThrowIfNull(method);

        return controllerType.IsDefined(typeof(AuthorizeAttribute), inherit: true)
            || method.IsDefined(typeof(AuthorizeAttribute), inherit: true);
    }

    /// <summary>Идентификатор пользователя по Cookie запроса или null, если сеанса нет, он неизвестен либо истёк.</summary>
    public static int? GetUserId(IHttpRequest request, IUserSessionService sessions)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(sessions);

        return sessions.GetUserId(request.GetCookie(SessionCookieName));
    }

    /// <summary>Разрешён ли доступ к действию для данного запроса.</summary>
    public static bool IsAuthorized(IHttpRequest request, IUserSessionService sessions, Type controllerType, MethodInfo method)
    {
        return !IsRequired(controllerType, method) || GetUserId(request, sessions).HasValue;
    }
}
