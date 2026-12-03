using System.Net;
using System.Text;

namespace MiniHttpServer.Framework.Context;

/// <summary>
/// Простейшая реализация <see cref="IHttpContext"/> в памяти.
/// Нужна для модульных тестов обработчиков и контроллеров: сеть и HttpListener не используются.
/// </summary>
public sealed class InMemoryHttpContext : IHttpContext
{
    public InMemoryHttpContext(InMemoryHttpRequest request, InMemoryHttpResponse? response = null)
    {
        Request = request ?? throw new ArgumentNullException(nameof(request));
        Response = response ?? new InMemoryHttpResponse();
        MemoryResponse = response ?? (InMemoryHttpResponse)Response;
    }

    public IHttpRequest Request { get; }

    public IHttpResponse Response { get; }

    /// <summary>Тот же ответ с доступом к записанному телу и заголовкам.</summary>
    public InMemoryHttpResponse MemoryResponse { get; }

    /// <summary>Создаёт GET-запрос. Query можно передать в path: "/test/details?id=1".</summary>
    public static InMemoryHttpContext Get(string pathAndQuery)
    {
        return new InMemoryHttpContext(InMemoryHttpRequest.Create("GET", pathAndQuery));
    }

    /// <summary>Создаёт запрос заданного метода с Cookie (имитация браузера, который уже получил Cookie).</summary>
    public static InMemoryHttpContext WithCookie(string method, string pathAndQuery, string cookieName, string cookieValue)
    {
        InMemoryHttpRequest request = InMemoryHttpRequest.Create(method, pathAndQuery);
        request.SetRequestCookie(cookieName, cookieValue);
        return new InMemoryHttpContext(request);
    }

    /// <summary>Создаёт POST-запрос с телом формы application/x-www-form-urlencoded.</summary>
    public static InMemoryHttpContext PostForm(string pathAndQuery, string formBody)
    {
        InMemoryHttpRequest request = InMemoryHttpRequest.Create("POST", pathAndQuery);
        request.SetBody(formBody, "application/x-www-form-urlencoded");
        return new InMemoryHttpContext(request);
    }
}

/// <summary>Запрос в памяти.</summary>
public sealed class InMemoryHttpRequest : IHttpRequest
{
    private readonly Dictionary<string, string> _headers = new(StringComparer.OrdinalIgnoreCase);
    private byte[] _body = Array.Empty<byte>();
    private long? _declaredLength;

    public string HttpMethod { get; set; } = "GET";

    public string Path { get; set; } = "/";

    public string PathBase { get; set; } = string.Empty;

    public string RawUrl { get; set; } = "/";

    public Dictionary<string, string> QueryValues { get; } = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, string> Query => QueryValues;

    public string? ContentType { get; set; }

    public long ContentLength64 => _declaredLength ?? _body.Length;

    public Encoding ContentEncoding { get; set; } = Encoding.UTF8;

    public Stream InputStream => new MemoryStream(_body, writable: false);

    public string? GetHeader(string name) => _headers.TryGetValue(name, out string? value) ? value : null;

    public void SetRequestHeader(string name, string value) => _headers[name] = value;

    private readonly Dictionary<string, string> _cookies = new(StringComparer.Ordinal);

    public bool IsSecureConnection { get; set; }

    public string? GetCookie(string name) => _cookies.TryGetValue(name, out string? value) ? value : null;

    /// <summary>Имитирует Cookie, которую прислал браузер.</summary>
    public void SetRequestCookie(string name, string value) => _cookies[name] = value;

    /// <summary>Задаёт тело запроса и его Content-Type.</summary>
    public void SetBody(string body, string? contentType)
    {
        _body = ContentEncoding.GetBytes(body);
        ContentType = contentType;
    }

    /// <summary>Задаёт тело запроса в виде байтов.</summary>
    public void SetBody(byte[] body, string? contentType)
    {
        _body = body;
        ContentType = contentType;
    }

    /// <summary>Переопределяет заявленную длину тела (например, чтобы проверить ограничение размера).</summary>
    public void DeclareContentLength(long length) => _declaredLength = length;

    /// <summary>Создаёт запрос; query-строка из <paramref name="pathAndQuery"/> разбирается автоматически.</summary>
    public static InMemoryHttpRequest Create(string method, string pathAndQuery)
    {
        int queryIndex = pathAndQuery.IndexOf('?');
        string path = queryIndex >= 0 ? pathAndQuery.Substring(0, queryIndex) : pathAndQuery;

        var request = new InMemoryHttpRequest
        {
            HttpMethod = method.ToUpperInvariant(),
            Path = path.Length == 0 ? "/" : path,
            RawUrl = pathAndQuery
        };

        if (queryIndex >= 0)
        {
            foreach (KeyValuePair<string, string> pair in Routing.FormUrlEncodedParser.Parse(pathAndQuery.Substring(queryIndex + 1)))
            {
                request.QueryValues[pair.Key] = pair.Value;
            }
        }

        return request;
    }
}

/// <summary>Ответ в памяти: тело и заголовки доступны для проверок в тестах.</summary>
public sealed class InMemoryHttpResponse : IHttpResponse
{
    private readonly MemoryStream _stream = new();

    public int StatusCode { get; set; } = 200;

    public string? ContentType { get; set; }

    public long ContentLength64 { get; set; } = -1;

    public Stream OutputStream => _stream;

    public bool IsClosed { get; private set; }

    public Dictionary<string, string> Headers { get; } = new(StringComparer.OrdinalIgnoreCase);

    public int CloseCount { get; private set; }

    public void SetHeader(string name, string value) => Headers[name] = value;

    /// <summary>Cookie, добавленные в ответ (в порядке установки).</summary>
    public List<Cookie> Cookies { get; } = new();

    public void SetCookie(Cookie cookie)
    {
        ArgumentNullException.ThrowIfNull(cookie);
        Cookies.Add(cookie);
    }

    public void Close()
    {
        CloseCount++;
        IsClosed = true;
    }

    /// <summary>Записанное тело как массив байтов.</summary>
    public byte[] BodyBytes => _stream.ToArray();

    /// <summary>Записанное тело как UTF-8 текст.</summary>
    public string BodyText => Encoding.UTF8.GetString(_stream.ToArray());
}
