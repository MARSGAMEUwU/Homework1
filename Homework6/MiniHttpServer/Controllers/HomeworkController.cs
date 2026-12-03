using System.Net;
using System.Net.Mail;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Services;

namespace MiniHttpServer.Controllers;

[Controller]
public class HomeworkController(HttpListenerContext context) : BaseController(context)
{
    private readonly IHomeworkService homeworkService = new HomeworkService();

    [Post]
    public IHttpResult Send(string recipient = "")
    {
        if (!MailAddress.TryCreate(recipient, out var address) || address.Address != recipient.Trim())
            return Error("Укажите один корректный адрес получателя.", HttpStatusCode.BadRequest);

        try
        {
            homeworkService.Send(address);
            return Json(new { success = true, message = "Сообщение отправлено" });
        }
        catch (HttpRequestException ex) when (ex.StatusCode.HasValue)
        {
            return Error("Не удалось отправить сообщение", ex.StatusCode.Value);
        }
        catch (Exception)
        {
            return Error("Не удалось отправить сообщение", HttpStatusCode.InternalServerError);
        }
    }

    private IHttpResult Error(string message, HttpStatusCode status) =>
        Json(new { success = false, message }, status);
}
