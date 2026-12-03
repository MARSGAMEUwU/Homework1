using MiniHttpServer.Framework.Context;

namespace MiniHttpServer.Framework.Results;

/// <summary>Перенаправление (301 или 302) на другой адрес.</summary>
public sealed class RedirectResult : IHttpResult
{
    public RedirectResult(string location, bool permanent = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(location);

        if (location.IndexOfAny(new[] { '\r', '\n' }) >= 0)
        {
            throw new ArgumentException("Адрес перенаправления не может содержать переводы строк.", nameof(location));
        }

        Location = location;
        Permanent = permanent;
    }

    public string Location { get; }

    public bool Permanent { get; }

    public Task ExecuteAsync(IHttpResponse response, CancellationToken cancellationToken = default)
    {
        ResponseWriter.EnsureOpen(response);
        response.SetHeader("Location", Location);

        return ResponseWriter.WriteAsync(
            response, Permanent ? 301 : 302, "text/plain; charset=utf-8", Array.Empty<byte>(), cancellationToken);
    }
}
