using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Logging;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework;

/// <summary>
/// HTTP-сервер на основе <see cref="HttpListener"/>. Отвечает только за жизненный цикл:
/// запуск, приём запросов, передачу их первому обработчику цепочки и остановку.
/// Логики статических файлов, маршрутизации и ответа 404 здесь нет — она в обработчиках.
/// </summary>
/// <remarks>
/// Каждый запрос обрабатывается в отдельной задаче, число одновременных запросов ограничено
/// <see cref="ServerSettings.MaxConcurrentRequests"/>. Ошибка в одном запросе не влияет на остальные.
/// </remarks>
public sealed class HttpServer : IDisposable
{
    private readonly ServerSettings _settings;
    private readonly RequestHandler _firstHandler;
    private readonly IServerLogger _logger;
    private readonly object _sync = new();
    private readonly ConcurrentDictionary<Task, byte> _inFlight = new();

    private HttpListener? _listener;
    private CancellationTokenSource? _stopAccepting;
    private CancellationTokenSource? _abortRequests;
    private Task? _acceptLoop;
    private bool _running;

    public HttpServer(ServerSettings settings, RequestHandler firstHandler, IServerLogger? logger = null)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _firstHandler = firstHandler ?? throw new ArgumentNullException(nameof(firstHandler));
        _logger = logger ?? NullServerLogger.Instance;
    }

    /// <summary>Сервер запущен и принимает запросы.</summary>
    public bool IsRunning
    {
        get
        {
            lock (_sync)
            {
                return _running;
            }
        }
    }

    /// <summary>Адрес, который прослушивает сервер.</summary>
    public string Prefix => _settings.Prefix;

    /// <summary>Запускает сервер. Исключения (занятый порт и т. п.) передаются вызывающему коду.</summary>
    public void Start()
    {
        lock (_sync)
        {
            if (_running)
            {
                throw new InvalidOperationException("Сервер уже запущен.");
            }

            _settings.EnsureValid();

            var listener = new HttpListener();
            listener.Prefixes.Add(_settings.Prefix);

            try
            {
                listener.Start();
            }
            catch
            {
                listener.Close();
                throw;
            }

            _listener = listener;
            _stopAccepting = new CancellationTokenSource();
            _abortRequests = new CancellationTokenSource();

            var gate = new SemaphoreSlim(_settings.MaxConcurrentRequests, _settings.MaxConcurrentRequests);
            CancellationToken stopToken = _stopAccepting.Token;
            CancellationToken abortToken = _abortRequests.Token;

            _running = true;
            _acceptLoop = Task.Run(() => AcceptLoopAsync(listener, gate, stopToken, abortToken));
        }

        _logger.Info($"Сервер запущен: {_settings.Prefix}");
    }

    /// <summary>
    /// Останавливает сервер: перестаёт принимать новые запросы, ждёт завершения текущих
    /// (не дольше <see cref="ServerSettings.ShutdownTimeoutSeconds"/>) и освобождает порт.
    /// Повторный вызов безопасен.
    /// </summary>
    public void Stop()
    {
        HttpListener? listener;
        CancellationTokenSource? stopAccepting;
        CancellationTokenSource? abortRequests;
        Task? acceptLoop;

        lock (_sync)
        {
            if (!_running)
            {
                return;
            }

            _running = false;
            listener = _listener;
            stopAccepting = _stopAccepting;
            abortRequests = _abortRequests;
            acceptLoop = _acceptLoop;
            _listener = null;
            _stopAccepting = null;
            _abortRequests = null;
            _acceptLoop = null;
        }

        _logger.Info("Остановка сервера...");

        try
        {
            stopAccepting?.Cancel();
            listener?.Stop();
        }
        catch (Exception ex) when (ex is ObjectDisposedException or HttpListenerException)
        {
            _logger.Warning("Слушатель уже остановлен: " + ex.Message);
        }

        TimeSpan timeout = TimeSpan.FromSeconds(_settings.ShutdownTimeoutSeconds);

        try
        {
            acceptLoop?.Wait(timeout);
        }
        catch (Exception ex)
        {
            _logger.Warning("Цикл приёма запросов завершился с ошибкой: " + ex.GetBaseException().Message);
        }

        Task[] pending = _inFlight.Keys.ToArray();
        if (pending.Length > 0 && !Task.WaitAll(pending, timeout))
        {
            _logger.Warning($"Не все запросы завершились за {_settings.ShutdownTimeoutSeconds} с — они будут прерваны.");
            abortRequests?.Cancel();
            Task.WaitAll(pending, TimeSpan.FromSeconds(2));
        }

        try
        {
            listener?.Close();
        }
        catch (ObjectDisposedException)
        {
        }

        stopAccepting?.Dispose();
        abortRequests?.Dispose();

        _logger.Info("Сервер остановлен.");
    }

    public void Dispose() => Stop();

    private async Task AcceptLoopAsync(
        HttpListener listener,
        SemaphoreSlim gate,
        CancellationToken stopToken,
        CancellationToken abortToken)
    {
        while (!stopToken.IsCancellationRequested)
        {
            try
            {
                await gate.WaitAsync(stopToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            HttpListenerContext listenerContext;
            try
            {
                listenerContext = await listener.GetContextAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException)
            {
                gate.Release();

                if (stopToken.IsCancellationRequested)
                {
                    break;
                }

                _logger.Error("Ошибка при ожидании запроса.", ex);
                await DelayQuietlyAsync(stopToken).ConfigureAwait(false);
                continue;
            }
            catch (Exception ex)
            {
                gate.Release();
                _logger.Error("Непредвиденная ошибка в цикле приёма запросов.", ex);
                await DelayQuietlyAsync(stopToken).ConfigureAwait(false);
                continue;
            }

            Task requestTask = Task.Run(() => ProcessRequestAsync(listenerContext, abortToken));
            _inFlight[requestTask] = 0;

            _ = requestTask.ContinueWith(
                finished =>
                {
                    _inFlight.TryRemove(finished, out _);
                    gate.Release();
                },
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }
    }

    private static async Task DelayQuietlyAsync(CancellationToken token)
    {
        try
        {
            await Task.Delay(100, token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
    }

    /// <summary>Обрабатывает один запрос. Не выбрасывает исключений наружу.</summary>
    private async Task ProcessRequestAsync(HttpListenerContext listenerContext, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        IHttpContext? context = null;
        string description = "(неизвестный запрос)";

        try
        {
            context = new HttpListenerContextAdapter(listenerContext, _settings.BasePath);
            description = $"{context.Request.HttpMethod} {context.Request.RawUrl}";

            context.Response.SetHeader("Server", _settings.ServerName);
            context.Response.SetHeader("X-Content-Type-Options", "nosniff");

            await _firstHandler.HandleAsync(context, cancellationToken).ConfigureAwait(false);

            if (!context.Response.IsClosed)
            {
                _logger.Error($"Ни один обработчик не завершил запрос {description}: проверьте цепочку (в конце должен быть NotFoundHandler).");
                await TrySendInternalErrorAsync(context).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.Warning($"Обработка запроса {description} прервана при остановке сервера.");
            await TrySendInternalErrorAsync(context).ConfigureAwait(false);
        }
        catch (Exception ex) when (IsClientDisconnect(ex))
        {
            _logger.Warning($"Клиент разорвал соединение: {description}.");
        }
        catch (Exception ex)
        {
            _logger.Error($"Ошибка при обработке запроса {description}.", ex);
            await TrySendInternalErrorAsync(context).ConfigureAwait(false);
        }
        finally
        {
            stopwatch.Stop();

            if (context != null)
            {
                context.Response.Close();
                _logger.Info($"{description} -> {SafeStatusCode(context.Response)} ({stopwatch.ElapsedMilliseconds} мс)");
            }
            else
            {
                AbortQuietly(listenerContext);
            }
        }
    }

    private static bool IsClientDisconnect(Exception ex)
    {
        return ex is HttpListenerException or IOException or ObjectDisposedException;
    }

    private static int SafeStatusCode(IHttpResponse response)
    {
        try
        {
            return response.StatusCode;
        }
        catch (Exception)
        {
            return 0;
        }
    }

    private static async Task TrySendInternalErrorAsync(IHttpContext? context)
    {
        if (context == null || context.Response.IsClosed)
        {
            return;
        }

        try
        {
            await new TextResult("500 Internal Server Error", 500).ExecuteAsync(context.Response).ConfigureAwait(false);
        }
        catch (Exception)
        {
            // Заголовки уже отправлены или клиент отключился — остаётся только закрыть ответ (в finally).
        }
    }

    private static void AbortQuietly(HttpListenerContext listenerContext)
    {
        try
        {
            listenerContext.Response.Abort();
        }
        catch (Exception)
        {
        }
    }
}
