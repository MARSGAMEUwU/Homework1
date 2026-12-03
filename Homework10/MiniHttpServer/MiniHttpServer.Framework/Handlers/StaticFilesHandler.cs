using System.Globalization;
using MiniHttpServer.Framework.Content;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Logging;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.Routing;

namespace MiniHttpServer.Framework.Handlers;

/// <summary>
/// Отдаёт статические файлы из каталога сайтов. Если файл не найден — передаёт запрос дальше.
/// Защищён от выхода за пределы каталога и не отдаёт «скрытые» файлы (.git, .env…).
/// </summary>
public sealed class StaticFilesHandler : RequestHandler
{
    private const int BufferSize = 81920;

    private readonly string _rootDirectory;
    private readonly IMimeTypeProvider _mimeTypes;
    private readonly string _defaultDocument;
    private readonly IServerLogger _logger;

    public StaticFilesHandler(
        string rootDirectory,
        IMimeTypeProvider mimeTypes,
        string defaultDocument = "index.html",
        IServerLogger? logger = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultDocument);

        _rootDirectory = Path.GetFullPath(rootDirectory);
        _mimeTypes = mimeTypes ?? throw new ArgumentNullException(nameof(mimeTypes));
        _defaultDocument = defaultDocument;
        _logger = logger ?? NullServerLogger.Instance;
    }

    public override async Task HandleAsync(IHttpContext context, CancellationToken cancellationToken = default)
    {
        IHttpRequest request = context.Request;
        bool isHead = request.HttpMethod == "HEAD";

        if (request.HttpMethod != "GET" && !isHead)
        {
            await HandleNextAsync(context, cancellationToken).ConfigureAwait(false);
            return;
        }

        string path = request.Path;

        if (ContainsHiddenSegment(path))
        {
            await HandleNextAsync(context, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (!PathGuard.TryResolve(_rootDirectory, path, out string fullPath))
        {
            _logger.Warning($"Заблокирована попытка выхода за пределы каталога статических файлов: {request.RawUrl}");
            await HandleNextAsync(context, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (Directory.Exists(fullPath))
        {
            if (!path.EndsWith('/'))
            {
                // Без завершающего слэша относительные ссылки страницы (css/style.css) сломались бы.
                string location = request.PathBase + RequestPath.EncodePath(path) + "/" + QueryPart(request.RawUrl);
                await ExecuteResultAsync(context, new RedirectResult(location, permanent: true), cancellationToken).ConfigureAwait(false);
                return;
            }

            fullPath = Path.Combine(fullPath, _defaultDocument);
        }

        FileStream? stream = TryOpen(fullPath);
        if (stream == null)
        {
            await HandleNextAsync(context, cancellationToken).ConfigureAwait(false);
            return;
        }

        await using (stream)
        {
            IHttpResponse response = context.Response;
            response.StatusCode = 200;
            response.ContentType = _mimeTypes.GetContentType(fullPath);
            response.ContentLength64 = stream.Length;
            response.SetHeader(
                "Last-Modified",
                File.GetLastWriteTimeUtc(fullPath).ToString("R", CultureInfo.InvariantCulture));

            if (!isHead)
            {
                await stream.CopyToAsync(response.OutputStream, BufferSize, cancellationToken).ConfigureAwait(false);
            }

            response.Close();
        }
    }

    private FileStream? TryOpen(string fullPath)
    {
        if (!File.Exists(fullPath))
        {
            return null;
        }

        try
        {
            return new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete,
                BufferSize,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Файл удалили между проверкой и открытием либо к нему нет доступа — для клиента это «не найдено».
            _logger.Warning($"Не удалось открыть файл '{fullPath}': {ex.Message}");
            return null;
        }
    }

    private static bool ContainsHiddenSegment(string path)
    {
        foreach (string segment in path.Split('/', '\\'))
        {
            if (segment.Length > 1 && segment[0] == '.' && segment != "..")
            {
                return true;
            }
        }

        return false;
    }

    private static string QueryPart(string rawUrl)
    {
        int index = rawUrl.IndexOf('?');
        return index >= 0 ? rawUrl.Substring(index) : string.Empty;
    }
}
