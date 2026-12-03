using System.Reflection;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Logging;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.Routing;

namespace MiniHttpServer.Framework.Handlers;

/// <summary>
/// Выполняет динамические запросы: находит метод контроллера по маршруту /{controller}/{method},
/// привязывает параметры из query и тела запроса, вызывает метод и выполняет возвращённый <see cref="IHttpResult"/>.
/// Если маршрут не найден — передаёт запрос следующему обработчику.
/// Любые ошибки контроллера превращаются в ответ 500 и не останавливают сервер.
/// </summary>
public sealed class ControllersHandler : RequestHandler
{
    private readonly RouteTable _routes;
    private readonly IServiceProvider _services;
    private readonly ControllerFactory _factory;
    private readonly IServerLogger _logger;
    private readonly long _maxBodyBytes;

    public ControllersHandler(
        RouteTable routes,
        IServiceProvider services,
        IServerLogger? logger = null,
        long maxBodyBytes = 1_048_576)
    {
        _routes = routes ?? throw new ArgumentNullException(nameof(routes));
        _services = services ?? throw new ArgumentNullException(nameof(services));
        _factory = new ControllerFactory(services);
        _logger = logger ?? NullServerLogger.Instance;
        _maxBodyBytes = maxBodyBytes;
    }

    public override async Task HandleAsync(IHttpContext context, CancellationToken cancellationToken = default)
    {
        IHttpRequest request = context.Request;
        RouteMatch match = _routes.Match(request.HttpMethod, request.Path);

        if (match.Kind == RouteMatchKind.NotFound)
        {
            await HandleNextAsync(context, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (match.Kind == RouteMatchKind.MethodNotAllowed)
        {
            context.Response.SetHeader("Allow", string.Join(", ", match.AllowedMethods));
            await ExecuteResultAsync(context, new TextResult("405 Method Not Allowed", 405), cancellationToken).ConfigureAwait(false);
            return;
        }

        RouteDescriptor route = match.Route!;

        // Проверка входа выполняется до чтения тела запроса и до создания контроллера.
        IHttpResult? denied = CheckAuthorization(route, request);
        if (denied != null)
        {
            await ExecuteResultAsync(context, denied, cancellationToken).ConfigureAwait(false);
            return;
        }

        ParameterReadResult read = await RequestParameterReader.ReadAsync(request, _maxBodyBytes, cancellationToken).ConfigureAwait(false);
        if (!read.Success)
        {
            await ExecuteResultAsync(context, new TextResult(read.Error ?? "Bad Request", read.ErrorStatusCode), cancellationToken).ConfigureAwait(false);
            return;
        }

        BindingResult binding = ParameterBinder.Bind(route, read.Values, cancellationToken);
        if (!binding.Success)
        {
            await ExecuteResultAsync(context, new TextResult("400 Bad Request: " + binding.Error, 400), cancellationToken).ConfigureAwait(false);
            return;
        }

        IHttpResult result = await InvokeAsync(route, context, binding.Arguments, cancellationToken).ConfigureAwait(false);
        await ExecuteResultAsync(context, result, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Возвращает ответ-отказ (401), если действие защищено [Authorize], а действующего сеанса нет.</summary>
    private IHttpResult? CheckAuthorization(RouteDescriptor route, IHttpRequest request)
    {
        if (!AuthorizationPolicy.IsRequired(route.ControllerType, route.Method))
        {
            return null;
        }

        if (_services.GetService(typeof(IUserSessionService)) is not IUserSessionService sessions)
        {
            // Ошибка конфигурации: защищённый метод есть, а сервиса сеансов нет. Доступ закрыт, причина — в журнале.
            _logger.Error($"Метод {route.ControllerType.Name}.{route.Method.Name} помечен [Authorize], но IUserSessionService не зарегистрирован.");
            return InternalError();
        }

        return AuthorizationPolicy.GetUserId(request, sessions).HasValue
            ? null
            : new TextResult("401 Unauthorized", 401);
    }

    /// <summary>Создаёт контроллер, вызывает действие и возвращает результат; ошибки превращает в ответ 500.</summary>
    private async Task<IHttpResult> InvokeAsync(
        RouteDescriptor route,
        IHttpContext context,
        object?[] arguments,
        CancellationToken cancellationToken)
    {
        object? controller = null;

        try
        {
            if (route.ReturnKind == ActionReturnKind.Invalid)
            {
                _logger.Error(
                    $"Метод {route.ControllerType.Name}.{route.Method.Name} возвращает {route.Method.ReturnType.Name}, " +
                    "а должен возвращать IHttpResult или Task<IHttpResult>.");
                return InternalError();
            }

            controller = _factory.Create(route.ControllerType);

            if (controller is BaseController baseController)
            {
                baseController.Initialize(context, _services);
            }

            object? raw = route.Method.Invoke(controller, arguments);

            object? value = raw;
            if (route.ReturnKind == ActionReturnKind.AsyncResult)
            {
                var task = (Task)raw!;
                await task.ConfigureAwait(false);
                value = task.GetType().GetProperty("Result")!.GetValue(task);
            }

            if (value is IHttpResult result)
            {
                return result;
            }

            _logger.Error($"Метод {route.ControllerType.Name}.{route.Method.Name} вернул null вместо IHttpResult.");
            return InternalError();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TargetInvocationException ex)
        {
            _logger.Error($"Ошибка в {route.ControllerType.Name}.{route.Method.Name}.", ex.InnerException ?? ex);
            return InternalError();
        }
        catch (Exception ex)
        {
            _logger.Error($"Не удалось выполнить {route.ControllerType.Name}.{route.Method.Name}.", ex);
            return InternalError();
        }
        finally
        {
            await DisposeControllerAsync(controller).ConfigureAwait(false);
        }
    }

    private async Task DisposeControllerAsync(object? controller)
    {
        try
        {
            if (controller is IAsyncDisposable asyncDisposable)
            {
                await asyncDisposable.DisposeAsync().ConfigureAwait(false);
            }
            else if (controller is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
        catch (Exception ex)
        {
            _logger.Error("Ошибка при освобождении контроллера.", ex);
        }
    }

    // Клиенту не раскрываются детали исключения: они записываются только в журнал.
    private static IHttpResult InternalError() => new TextResult("500 Internal Server Error", 500);
}
