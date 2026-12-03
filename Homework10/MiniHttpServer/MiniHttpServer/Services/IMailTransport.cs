using System.Net.Mail;

namespace MiniHttpServer.Services;

/// <summary>Низкоуровневая доставка готового письма. Подменяется в тестах, поэтому сеть им не нужна.</summary>
public interface IMailTransport
{
    Task SendAsync(MailMessage message, CancellationToken cancellationToken = default);
}
