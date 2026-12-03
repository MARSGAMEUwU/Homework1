using System.Net;
using System.Text;
using MiniHttpServer.Framework.Routing;

namespace MiniHttpServer.Framework.Context;

/// <summary>Адаптер <see cref="HttpListenerContext"/> к абстракции <see cref="IHttpContext"/>.</summary>
public sealed class HttpListenerContextAdapter : IHttpContext
{
    public HttpListenerContextAdapter(HttpListenerContext context, string basePath = "")
    {
        ArgumentNullException.ThrowIfNull(context);

        Request = new HttpListenerRequestAdapter(context.Request, basePath);
        Response = new HttpListenerResponseAdapter(context.Response);
    }

    public IHttpRequest Request { get; }

    public IHttpResponse Response { get; }
}

internal sealed class HttpListenerRequestAdapter : IHttpRequest
{
    private readonly HttpListenerRequest _request;

    public HttpListenerRequestAdapter(HttpListenerRequest request, string basePath)
    {
        _request = request;
        PathBase = RequestPath.NormalizeBasePath(basePath);

        string rawPath = request.Url?.AbsolutePath ?? "/";
        Path = RequestPath.StripBasePath(Uri.UnescapeDataString(rawPath), PathBase);

        string rawQuery = request.Url?.Query ?? string.Empty;
        Query = FormUrlEncodedParser.Parse(rawQuery.TrimStart('?'));
    }

    public string HttpMethod => _request.HttpMethod.ToUpperInvariant();

    public string Path { get; }

    public string PathBase { get; }

    public string RawUrl => _request.RawUrl ?? string.Empty;

    public IReadOnlyDictionary<string, string> Query { get; }

    public string? ContentType => _request.ContentType;

    public long ContentLength64 => _request.ContentLength64;

    public Encoding ContentEncoding => _request.ContentEncoding;

    public Stream InputStream => _request.InputStream;

    public string? GetHeader(string name) => _request.Headers[name];

    public string? GetCookie(string name) => _request.Cookies[name]?.Value;

    public bool IsSecureConnection => _request.IsSecureConnection;
}

internal sealed class HttpListenerResponseAdapter : IHttpResponse
{
    private readonly HttpListenerResponse _response;
    private int _closed;

    public HttpListenerResponseAdapter(HttpListenerResponse response)
    {
        _response = response;
    }

    public int StatusCode
    {
        get => _response.StatusCode;
        set => _response.StatusCode = value;
    }

    public string? ContentType
    {
        get => _response.ContentType;
        set => _response.ContentType = value;
    }

    public long ContentLength64
    {
        get => _response.ContentLength64;
        set => _response.ContentLength64 = value;
    }

    public Stream OutputStream => _response.OutputStream;

    public bool IsClosed => Volatile.Read(ref _closed) == 1;

    public void SetHeader(string name, string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(value);

        if (name.Equals("Location", StringComparison.OrdinalIgnoreCase))
        {
            _response.RedirectLocation = value;
        }
        else if (name.Equals("Content-Type", StringComparison.OrdinalIgnoreCase))
        {
            _response.ContentType = value;
        }
        else
        {
            _response.Headers[name] = value;
        }
    }

    public void SetCookie(Cookie cookie)
    {
        ArgumentNullException.ThrowIfNull(cookie);
        _response.SetCookie(cookie);
    }

    public void Close()
    {
        if (Interlocked.Exchange(ref _closed, 1) == 1)
        {
            return;
        }

        try
        {
            _response.Close();
        }
        catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException or IOException)
        {
            // Клиент уже отключился — закрывать больше нечего.
        }
    }
}
