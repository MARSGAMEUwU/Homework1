using System.Net;
using System.Net.Mail;

namespace MiniHttpServer.Services;

/// <summary>Доставка писем через <see cref="SmtpClient"/>: на SMTP-сервер или в каталог (.eml).</summary>
public sealed class SmtpMailTransport : IMailTransport
{
    private readonly EmailSettings _settings;

    public SmtpMailTransport(EmailSettings settings)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public async Task SendAsync(MailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        using var client = new SmtpClient();

        if (_settings.IsNetworkMode)
        {
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            client.Host = _settings.Host;
            client.Port = _settings.Port;
            client.EnableSsl = _settings.UseSsl;
            client.Timeout = Math.Max(1, _settings.TimeoutSeconds) * 1000;

            if (!string.IsNullOrWhiteSpace(_settings.UserName))
            {
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(_settings.UserName, _settings.GetPassword() ?? string.Empty);
            }
        }
        else
        {
            string directory = Path.IsPathRooted(_settings.PickupDirectory)
                ? _settings.PickupDirectory
                : Path.Combine(AppContext.BaseDirectory, _settings.PickupDirectory);

            Directory.CreateDirectory(directory);
            client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            client.PickupDirectoryLocation = directory;
        }

        await client.SendMailAsync(message, cancellationToken).ConfigureAwait(false);
    }
}
