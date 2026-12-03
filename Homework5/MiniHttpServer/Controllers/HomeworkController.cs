using System.Net;
using System.Net.Mail;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Services;

namespace MiniHttpServer.Controllers;

[Controller]
public class HomeworkController
{
    [Post]
    public string Send(string recipient = "")
    {
        if (!MailAddress.TryCreate(recipient, out var address) || address.Address != recipient.Trim())
            throw new HttpRequestException("Укажите один корректный адрес получателя.", null, HttpStatusCode.BadRequest);

        new HomeworkService().Send(address);
        return "Сообщение отправлено";
    }
}
