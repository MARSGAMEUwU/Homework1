using System.Net;
using System.Text;

namespace MiniHttpServer.Framework.Context;

/// <summary>
/// Абстракция HTTP-запроса. Позволяет тестировать обработчики и контроллеры
/// без запуска HttpListener и реальной сети.
/// </summary>
public interface IHttpRequest
{
    /// <summary>HTTP-метод в верхнем регистре: GET, POST…</summary>
    string HttpMethod { get; }

    /// <summary>Декодированный путь запроса относительно базового пути сервера; всегда начинается с '/'.</summary>
    string Path { get; }

    /// <summary>Базовый путь сервера ("" или "/connection"), вырезанный из <see cref="Path"/>.</summary>
    string PathBase { get; }

    /// <summary>Исходная строка запроса (путь и query) в том виде, как её прислал клиент.</summary>
    string RawUrl { get; }

    /// <summary>Параметры query-строки (имена нечувствительны к регистру).</summary>
    IReadOnlyDictionary<string, string> Query { get; }

    /// <summary>Значение заголовка Content-Type запроса.</summary>
    string? ContentType { get; }

    /// <summary>Длина тела запроса; -1, если неизвестна.</summary>
    long ContentLength64 { get; }

    /// <summary>Кодировка тела запроса.</summary>
    Encoding ContentEncoding { get; }

    /// <summary>Поток тела запроса.</summary>
    Stream InputStream { get; }

    /// <summary>Возвращает значение заголовка запроса или null.</summary>
    string? GetHeader(string name);

    /// <summary>Значение Cookie, присланной браузером (заголовок Cookie), или null, если её нет.</summary>
    string? GetCookie(string name);

    /// <summary>true, если запрос пришёл по защищённому соединению (HTTPS).</summary>
    bool IsSecureConnection { get; }
}

/// <summary>Абстракция HTTP-ответа.</summary>
public interface IHttpResponse
{
    int StatusCode { get; set; }

    string? ContentType { get; set; }

    long ContentLength64 { get; set; }

    /// <summary>Поток тела ответа.</summary>
    Stream OutputStream { get; }

    /// <summary>true, если ответ уже завершён (повторная запись и закрытие запрещены).</summary>
    bool IsClosed { get; }

    /// <summary>Устанавливает заголовок ответа.</summary>
    void SetHeader(string name, string value);

    /// <summary>Добавляет в ответ заголовок Set-Cookie. Для удаления Cookie задайте срок действия в прошлом.</summary>
    void SetCookie(Cookie cookie);

    /// <summary>Завершает ответ. Повторный вызов безопасен.</summary>
    void Close();
}

/// <summary>Контекст обработки одного HTTP-запроса.</summary>
public interface IHttpContext
{
    IHttpRequest Request { get; }

    IHttpResponse Response { get; }
}
