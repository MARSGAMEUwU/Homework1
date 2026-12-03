using MiniHttpServer.Framework.Context;

namespace MiniHttpServer.Framework.Routing;

/// <summary>Результат чтения параметров запроса.</summary>
public sealed class ParameterReadResult
{
    private ParameterReadResult(IReadOnlyDictionary<string, string> values, int errorStatusCode, string? error)
    {
        Values = values;
        ErrorStatusCode = errorStatusCode;
        Error = error;
    }

    public IReadOnlyDictionary<string, string> Values { get; }

    /// <summary>0 — ошибок нет; иначе HTTP-статус, который нужно вернуть клиенту (413, 415).</summary>
    public int ErrorStatusCode { get; }

    public string? Error { get; }

    public bool Success => ErrorStatusCode == 0;

    public static ParameterReadResult Ok(IReadOnlyDictionary<string, string> values) => new(values, 0, null);

    public static ParameterReadResult Fail(int statusCode, string error) =>
        new(new Dictionary<string, string>(), statusCode, error);
}

/// <summary>Собирает значения параметров из тела (application/x-www-form-urlencoded) и query-строки.</summary>
public static class RequestParameterReader
{
    private const string FormContentType = "application/x-www-form-urlencoded";

    public static async Task<ParameterReadResult> ReadAsync(
        IHttpRequest request,
        long maxBodyBytes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Значения тела имеют приоритет над query: сначала добавляем их.
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (HasBody(request))
        {
            if (request.ContentLength64 > maxBodyBytes)
            {
                return ParameterReadResult.Fail(413, "Тело запроса слишком большое.");
            }

            byte[]? body = await ReadBoundedAsync(request.InputStream, maxBodyBytes, cancellationToken).ConfigureAwait(false);
            if (body == null)
            {
                return ParameterReadResult.Fail(413, "Тело запроса слишком большое.");
            }

            if (body.Length > 0)
            {
                string mediaType = (request.ContentType ?? string.Empty).Split(';')[0].Trim();
                if (!mediaType.Equals(FormContentType, StringComparison.OrdinalIgnoreCase))
                {
                    return ParameterReadResult.Fail(
                        415, $"Неподдерживаемый Content-Type. Ожидается {FormContentType}.");
                }

                string text = request.ContentEncoding.GetString(body);
                foreach (KeyValuePair<string, string> pair in FormUrlEncodedParser.Parse(text))
                {
                    values.TryAdd(pair.Key, pair.Value);
                }
            }
        }

        foreach (KeyValuePair<string, string> pair in request.Query)
        {
            values.TryAdd(pair.Key, pair.Value);
        }

        return ParameterReadResult.Ok(values);
    }

    private static bool HasBody(IHttpRequest request)
    {
        bool methodWithBody = request.HttpMethod is "POST" or "PUT" or "PATCH";
        return methodWithBody && request.ContentLength64 != 0;
    }

    /// <summary>Читает поток целиком, но не больше лимита; null — лимит превышен.</summary>
    private static async Task<byte[]?> ReadBoundedAsync(Stream stream, long maxBytes, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];

        while (true)
        {
            int read = await stream.ReadAsync(chunk.AsMemory(0, chunk.Length), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            if (buffer.Length + read > maxBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
