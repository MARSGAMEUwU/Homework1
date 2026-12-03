using System.Net.Mail;

namespace MiniHttpServer.Services;

public interface IHomeworkService
{
    void Send(MailAddress recipient);
}
