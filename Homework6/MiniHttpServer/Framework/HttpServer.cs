using System.Net;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Handlers;

namespace MiniHttpServer.Framework;

public class HttpServer
{
    private readonly HttpListener listener = new();
    private readonly RequestHandler handler;
    private volatile bool stopping;

    public HttpServer(RequestHandler handler)
    {
        this.handler = handler;
    }

    public Task Start()
    {
        ServerSettings settings = ConfigurationManager.Instance.Settings;

        listener.Prefixes.Add($"http://{settings.Host}:{settings.Port}/{settings.Path.Trim('/')}/");
        listener.Prefixes.Add($"http://{settings.Host}:{settings.Port}/");
        stopping = false;
        listener.Start();
        Console.WriteLine("Сервер запущен. Введите stop для остановки.");
        return ListenAsync();
    }

    public void Stop()
    {
        stopping = true;
        listener.Stop();
        Console.WriteLine("Сервер остановлен.");
    }

    private async Task ListenAsync()
    {
        try
        {
            while (!stopping)
            {
                HttpListenerContext context = await listener.GetContextAsync();
                try
                {
                    await handler.HandleAsync(context);
                    Console.WriteLine("Запрос обработан.");
                }
                catch (Exception ex) when (ex is HttpListenerException or IOException)
                {
                    Console.WriteLine($"Ошибка отправки ответа: {ex.Message}");
                }
            }
        }
        catch (HttpListenerException) when (stopping) { }
        catch (ObjectDisposedException) when (stopping) { }
    }
}
