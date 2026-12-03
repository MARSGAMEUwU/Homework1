using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Content;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.Controllers;

/// <summary>
/// Базовый класс контроллеров. Хранит контекст <b>текущего</b> запроса (не в статическом поле:
/// на каждый запрос создаётся отдельный экземпляр контроллера) и предоставляет методы
/// формирования результатов: <see cref="Html"/>, <see cref="Json"/>, <see cref="Text"/>, <see cref="Page"/>.
/// </summary>
public abstract class BaseController
{
    private IHttpContext? _context;
    private IServiceProvider? _services;

    /// <summary>Контекст текущего HTTP-запроса.</summary>
    protected IHttpContext Context =>
        _context ?? throw new InvalidOperationException(
            "Контекст запроса не установлен: контроллер должен создаваться фреймворком и инициализироваться через Initialize().");

    /// <summary>Контейнер зависимостей приложения.</summary>
    protected IServiceProvider Services => _services ?? EmptyServiceProvider.Instance;

    /// <summary>Общий сервис пользовательских сеансов (один экземпляр на всё приложение).</summary>
    /// <exception cref="InvalidOperationException">Сервис не зарегистрирован в контейнере.</exception>
    protected IUserSessionService SessionService =>
        Services.GetService(typeof(IUserSessionService)) as IUserSessionService
        ?? throw new InvalidOperationException("Сервис сеансов IUserSessionService не зарегистрирован в контейнере зависимостей.");

    /// <summary>Идентификатор вошедшего пользователя по Cookie текущего запроса или null.</summary>
    protected int? CurrentUserId => AuthorizationPolicy.GetUserId(Context.Request, SessionService);

    /// <summary>Привязывает контроллер к запросу. Вызывается фреймворком один раз при создании контроллера.</summary>
    public void Initialize(IHttpContext context, IServiceProvider? services = null)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (_context != null)
        {
            throw new InvalidOperationException("Контроллер уже инициализирован: экземпляр нельзя использовать для другого запроса.");
        }

        _context = context;
        _services = services;
    }

    /// <summary>HTML-ответ из готовой разметки.</summary>
    protected IHttpResult Html(string html, int statusCode = 200) => new HtmlResult(html, statusCode);

    /// <summary>JSON-ответ из произвольного объекта.</summary>
    protected IHttpResult Json(object data, int statusCode = 200) => new JsonResult(data, statusCode);

    /// <summary>Ответ с простым текстом.</summary>
    protected IHttpResult Text(string text, int statusCode = 200) => new TextResult(text, statusCode);

    /// <summary>Перенаправление на другой адрес.</summary>
    protected IHttpResult Redirect(string location, bool permanent = false) => new RedirectResult(location, permanent);

    /// <summary>
    /// HTML-страница из шаблона. Путь указывается относительно каталога шаблонов
    /// (например, "User/Profile.html"); выход за пределы каталога запрещён.
    /// </summary>
    protected IHttpResult Page(string templatePath, object model, int statusCode = 200)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(templatePath);
        ArgumentNullException.ThrowIfNull(model);

        ServerSettings? settings = Services.GetService(typeof(ServerSettings)) as ServerSettings;
        string root = settings != null
            ? settings.ResolvePath(settings.TemplatesDirectoryPath)
            : System.IO.Path.Combine(AppContext.BaseDirectory, "Templates");

        if (!PathGuard.TryResolve(root, templatePath, out string fullPath))
        {
            throw new ArgumentException($"Недопустимый путь к шаблону: '{templatePath}'.", nameof(templatePath));
        }

        IHtmlTemplateRenderer renderer =
            Services.GetService(typeof(IHtmlTemplateRenderer)) as IHtmlTemplateRenderer
            ?? new HtmlTemplateRenderer();

        return new PageResult(fullPath, model, renderer, statusCode);
    }
}
