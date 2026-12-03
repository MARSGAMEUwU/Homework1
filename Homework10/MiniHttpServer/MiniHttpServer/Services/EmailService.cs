using System.Net.Mail;
using System.Text;
using MiniHttpServer.Framework.Logging;

namespace MiniHttpServer.Services;

/// <summary>Формирует письмо из <see cref="EmailMessage"/> и передаёт его транспорту.</summary>
public sealed class EmailService : IEmailService
{
    private const int MaxSubjectLength = 200;

    private readonly EmailSettings _settings;
    private readonly IMailTransport _transport;
    private readonly IServerLogger _logger;

    public EmailService(EmailSettings settings, IMailTransport transport, IServerLogger? logger = null)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _logger = logger ?? NullServerLogger.Instance;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentException.ThrowIfNullOrWhiteSpace(message.Subject, nameof(message));
        ArgumentException.ThrowIfNullOrWhiteSpace(message.Body, nameof(message));

        try
        {
            using var mail = new MailMessage
            {
                From = new MailAddress(_settings.FromAddress),
                Subject = SanitizeSubject(message.Subject),
                SubjectEncoding = Encoding.UTF8,
                Body = message.Body,
                BodyEncoding = Encoding.UTF8,
                IsBodyHtml = false
            };

            mail.To.Add(new MailAddress(string.IsNullOrWhiteSpace(message.To) ? _settings.ToAddress : message.To));

            await _transport.SendAsync(mail, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Подробности (адреса, настройки SMTP) остаются в журнале и не попадают к клиенту.
            _logger.Error("Не удалось отправить письмо.", ex);
            throw new EmailSendException("Не удалось отправить сообщение.", ex);
        }
    }

    // Переводы строк в теме позволили бы подставить произвольные заголовки письма.
    private static string SanitizeSubject(string subject)
    {
        string singleLine = subject.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return singleLine.Length > MaxSubjectLength ? singleLine.Substring(0, MaxSubjectLength) : singleLine;
    }
}
