using MiniHttpServer.Framework.Context;

namespace MiniHttpServer.Framework.Results;

/// <summary>Общая логика записи тела ответа, чтобы результаты её не дублировали.</summary>
internal static class ResponseWriter
{
    public static async Task WriteAsync(
        IHttpResponse response,
        int statusCode,
        string contentType,
        byte[] body,
        CancellationToken cancellationToken)
    {
        EnsureOpen(response);

        response.StatusCode = statusCode;
        response.ContentType = contentType;
        response.ContentLength64 = body.Length;

        if (body.Length > 0)
        {
            await response.OutputStream.WriteAsync(body.AsMemory(), cancellationToken).ConfigureAwait(false);
        }
    }

    public static void EnsureOpen(IHttpResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        if (response.IsClosed)
        {
            throw new InvalidOperationException("HTTP-ответ уже завершён: повторная запись невозможна.");
        }
    }

    public static void ValidateStatusCode(int statusCode)
    {
        if (statusCode < 100 || statusCode > 599)
        {
            throw new ArgumentOutOfRangeException(nameof(statusCode), statusCode, "HTTP-статус должен быть в диапазоне 100–599.");
        }
    }
}
