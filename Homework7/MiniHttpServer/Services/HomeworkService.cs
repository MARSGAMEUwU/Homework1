using System.Net;
using System.Net.Mail;
using MailKit.Security;
using MimeKit;
using MiniHttpServer.Framework.Configuration;

namespace MiniHttpServer.Services;

public class HomeworkService : IHomeworkService
{
    public void Send(MailAddress recipient)
    {
        SmtpSettings settings = ConfigurationManager.Instance.Settings.Smtp;
        bool localTest = settings.Host == IPAddress.Loopback.ToString() && settings.AppPassword.Length == 0;
        if (!MailAddress.TryCreate(settings.Sender, out var from) ||
            string.IsNullOrWhiteSpace(settings.Host) || settings.Port is < 1 or > 65535 ||
            (!localTest && string.IsNullOrWhiteSpace(settings.AppPassword)))
            throw new HttpRequestException("Проверьте настройки SMTP.", null, HttpStatusCode.ServiceUnavailable);

        using var email = new MimeMessage();
        email.From.Add(new MailboxAddress("", from.Address));
        email.To.Add(new MailboxAddress("", recipient.Address));
        email.Subject = "Домашняя работа 11-541";
        var body = new BodyBuilder { TextBody = "Исходники проекта MiniHttpServer во вложении." };
        body.Attachments.Add(Path.Combine(AppContext.BaseDirectory, "MiniHttpServer.zip"));
        email.Body = body.ToMessageBody();

        var security = settings.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;
        using var client = new MailKit.Net.Smtp.SmtpClient { Timeout = 15000 };
        try
        {
            client.Connect(settings.Host, settings.Port, localTest ? SecureSocketOptions.None : security);
            if (!localTest)
                client.Authenticate(settings.Sender, settings.AppPassword);
            client.Send(new MailKit.SendRequest(email));
        }
        catch (Exception ex) when (ex is IOException or System.Net.Sockets.SocketException
            or MailKit.CommandException or MailKit.ProtocolException or AuthenticationException
            or System.Security.Authentication.AuthenticationException)
        {
            Console.WriteLine($"Ошибка SMTP: {ex.GetType().Name}");
            throw new HttpRequestException("SMTP-сервер не подтвердил отправку.", ex, HttpStatusCode.BadGateway);
        }
    }
}
