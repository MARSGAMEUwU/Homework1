using System.Net;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Controllers;

/// <summary>
/// Демонстрация HTTP Cookie: создание, чтение и удаление. GET используется только для наглядности
/// (можно открыть в браузере и смотреть DevTools → Application → Cookies); вход и выход сделаны через POST.
/// </summary>
[Controller]
public class CookieController : BaseController
{
    public const string CookieName = "testCookie";
    public const string CookieValue = "HelloWorld";

    /// <summary>GET /cookie/set — устанавливает Cookie на 30 минут.</summary>
    [Get]
    public IHttpResult Set()
    {
        var cookie = new Cookie(CookieName, CookieValue, "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.AddMinutes(30)
        };

        Context.Response.SetCookie(cookie);

        return Html("<h1>Cookie установлена</h1>");
    }

    /// <summary>GET /cookie/get — показывает значение Cookie, которую прислал браузер (или null).</summary>
    [Get]
    public IHttpResult Get()
    {
        return Json(new { Value = Context.Request.GetCookie(CookieName) });
    }

    /// <summary>GET /cookie/delete — просит браузер удалить Cookie (срок действия в прошлом).</summary>
    [Get]
    public IHttpResult Delete()
    {
        var cookie = new Cookie(CookieName, string.Empty, "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.AddDays(-1)
        };

        Context.Response.SetCookie(cookie);

        return Html("<h1>Cookie удалена</h1>");
    }
}
