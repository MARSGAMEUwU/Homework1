using System.Net;
using System.Runtime.CompilerServices;

namespace MiniHttpServer.Framework.Results;

internal static class ResultWriter
{
    private static readonly ConditionalWeakTable<HttpListenerResponse, object> Started = new();
    private static readonly object Marker = new();

    public static async Task WriteAsync(HttpListenerResponse response, HttpStatusCode status,
        string contentType, byte[] content, CancellationToken cancellationToken)
    {
        if (!Started.TryAdd(response, Marker))
            return;

        try
        {
            Stream stream = response.OutputStream;
            if (!stream.CanWrite)
                return;

            response.StatusCode = (int)status;
            response.ContentType = contentType;
            bool noBody = status is HttpStatusCode.NoContent or HttpStatusCode.ResetContent or HttpStatusCode.NotModified;
            response.ContentLength64 = noBody ? 0 : content.Length;
            if (!noBody)
                await stream.WriteAsync(content, cancellationToken);
        }
        catch (ObjectDisposedException)
        {
            // Ответ уже закрыт.
        }
    }
}
