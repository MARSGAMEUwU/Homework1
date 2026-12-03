using System.Text;
using MiniHttpServer.Framework.Context;

namespace MiniHttpServer.Framework.Results;

/// <summary>HTTP-ответ с простым текстом.</summary>
public sealed class TextResult : IHttpResult
{
    public const string DefaultContentType = "text/plain; charset=utf-8";

    public TextResult(string text, int statusCode = 200, string contentType = DefaultContentType)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ResponseWriter.ValidateStatusCode(statusCode);

        Text = text;
        StatusCode = statusCode;
        ContentType = contentType;
    }

    public string Text { get; }

    public int StatusCode { get; }

    public string ContentType { get; }

    public Task ExecuteAsync(IHttpResponse response, CancellationToken cancellationToken = default)
    {
        return ResponseWriter.WriteAsync(response, StatusCode, ContentType, Encoding.UTF8.GetBytes(Text), cancellationToken);
    }
}
