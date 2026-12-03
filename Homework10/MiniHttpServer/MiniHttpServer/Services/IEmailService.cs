namespace MiniHttpServer.Services;

/// <summary>Отправка электронных писем. Контроллеры зависят от этого интерфейса, а не от SMTP.</summary>
public interface IEmailService
{
    /// <exception cref="EmailSendException">Письмо не удалось отправить.</exception>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
