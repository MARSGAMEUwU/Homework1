using System.Text;
using MiniHttpServer.Framework.Context;

namespace MiniHttpServer.Framework.Results;

/// <summary>HTTP-ответ с готовой HTML-разметкой (Content-Type: text/html; charset=utf-8).</summary>
/// <remarks>Разметка передаётся как есть: пользовательские данные нужно кодировать до вставки в неё.</remarks>
public sealed class HtmlResult : IHttpResult
{
    public const string ContentType = "text/html; charset=utf-8";

    public HtmlResult(string html, int statusCode = 200)
    {
        ArgumentNullException.ThrowIfNull(html);
        ResponseWriter.ValidateStatusCode(statusCode);

        Html = html;
        StatusCode = statusCode;
    }

    public string Html { get; }

    public int StatusCode { get; }

    public Task ExecuteAsync(IHttpResponse response, CancellationToken cancellationToken = default)
    {
        return ResponseWriter.WriteAsync(response, StatusCode, ContentType, Encoding.UTF8.GetBytes(Html), cancellationToken);
    }
}
