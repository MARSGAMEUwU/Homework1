using System.Net;
using System.Security.Cryptography;
using System.Text;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Logging;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Services;
using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer.Controllers;

/// <summary>
/// Приём учебной формы. Контроллер только проверяет данные и вызывает сервис:
/// работы с SMTP здесь нет. Реальные логины и пароли не принимаются и не пересылаются.
/// </summary>
[Controller]
public class AuthController : BaseController
{
    public const int MaxUserNameLength = 100;
    public const int MaxMessageLength = 2000;

    // Учебная учётная запись для локальной демонстрации. В реальной системе пользователей берут из базы
    // данных и сравнивают хеш пароля (например, PBKDF2/Argon2), а не открытый текст.
    public const string DemoLogin = "student";
    public const string DemoPassword = "test123";
    public const int DemoUserId = 1;

    private readonly IEmailService _emailService;
    private readonly IServerLogger _logger;

    public AuthController(IEmailService emailService, IServerLogger logger)
    {
        _emailService = emailService ?? throw new ArgumentNullException(nameof(emailService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>POST /auth/sendemail (поля формы demoUser и message).</summary>
    [Post]
    public async Task<IHttpResult> SendEmail(string demoUser, string message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(demoUser) || string.IsNullOrWhiteSpace(message))
        {
            return Json(new { success = false, message = "Заполните поля demoUser и message" }, 400);
        }

        if (demoUser.Length > MaxUserNameLength || message.Length > MaxMessageLength)
        {
            return Json(new { success = false, message = "Слишком длинное значение в одном из полей" }, 400);
        }

        var email = new EmailMessage(
            Subject: "Учебная форма: " + demoUser.Trim(),
            Body: $"Пользователь: {demoUser.Trim()}{Environment.NewLine}Сообщение: {message.Trim()}");

        try
        {
            await _emailService.SendAsync(email, cancellationToken).ConfigureAwait(false);
        }
        catch (EmailSendException ex)
        {
            _logger.Error("Отправка письма из формы не удалась.", ex);
            return Json(new { success = false, message = "Не удалось отправить сообщение" }, 502);
        }

        return Json(new { success = true, message = "Сообщение отправлено" });
    }

    /// <summary>POST /auth/login (login, password) — проверяет учётные данные, создаёт сеанс и ставит Cookie sessionId.</summary>
    [Post]
    public IHttpResult Login(string login, string password)
    {
        if (!CredentialsMatch(login, password))
        {
            return Json(new { Success = false, Message = "Неверный логин или пароль" }, 401);
        }

        // Если у браузера уже был сеанс, он закрывается: новый вход всегда получает новый идентификатор.
        SessionService.RemoveSession(Context.Request.GetCookie(AuthorizationPolicy.SessionCookieName));

        string sessionId = SessionService.CreateSession(DemoUserId);

        Context.Response.SetCookie(new Cookie(AuthorizationPolicy.SessionCookieName, sessionId, "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.Add(UserSessionService.DefaultLifetime)
        });

        return Json(new { Success = true, Message = "Вход выполнен" });
    }

    /// <summary>POST /auth/logout — удаляет сеанс на сервере и Cookie в браузере.</summary>
    [Post]
    public IHttpResult Logout()
    {
        SessionService.RemoveSession(Context.Request.GetCookie(AuthorizationPolicy.SessionCookieName));

        Context.Response.SetCookie(new Cookie(AuthorizationPolicy.SessionCookieName, string.Empty, "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.AddDays(-1)
        });

        return Json(new { Success = true, Message = "Выход выполнен" });
    }

    // Сравнение за постоянное время: по скорости ответа нельзя подобрать правильные символы.
    private static bool CredentialsMatch(string? login, string? password)
    {
        bool loginOk = FixedTimeEquals(login, DemoLogin);
        bool passwordOk = FixedTimeEquals(password, DemoPassword);
        return loginOk & passwordOk;
    }

    private static bool FixedTimeEquals(string? actual, string expected)
    {
        byte[] left = SHA256.HashData(Encoding.UTF8.GetBytes(actual ?? string.Empty));
        byte[] right = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        return CryptographicOperations.FixedTimeEquals(left, right);
    }
}
