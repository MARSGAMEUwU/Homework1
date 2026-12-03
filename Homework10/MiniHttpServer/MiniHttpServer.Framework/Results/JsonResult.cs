using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using MiniHttpServer.Framework.Context;

namespace MiniHttpServer.Framework.Results;

/// <summary>HTTP-ответ в формате JSON (Content-Type: application/json; charset=utf-8).</summary>
public sealed class JsonResult : IHttpResult
{
    public const string ContentType = "application/json; charset=utf-8";

    // Кириллица остаётся читаемой, а символы <, >, & и ' по-прежнему экранируются.
    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    private readonly JsonSerializerOptions _options;

    public JsonResult(object data, int statusCode = 200, JsonSerializerOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(data);
        ResponseWriter.ValidateStatusCode(statusCode);

        Data = data;
        StatusCode = statusCode;
        _options = options ?? DefaultOptions;
    }

    public object Data { get; }

    public int StatusCode { get; }

    public Task ExecuteAsync(IHttpResponse response, CancellationToken cancellationToken = default)
    {
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(Data, Data.GetType(), _options);
        return ResponseWriter.WriteAsync(response, StatusCode, ContentType, body, cancellationToken);
    }
}
