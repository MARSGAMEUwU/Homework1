using MiniHttpServer.Framework.Logging;

namespace MiniHttpServer.Framework.UnitTests.Fakes;

/// <summary>Журнал, запоминающий сообщения для проверок в тестах.</summary>
public sealed class ListLogger : IServerLogger
{
    public List<string> Infos { get; } = new();

    public List<string> Warnings { get; } = new();

    public List<string> Errors { get; } = new();

    public List<Exception> Exceptions { get; } = new();

    public void Info(string message) => Infos.Add(message);

    public void Warning(string message) => Warnings.Add(message);

    public void Error(string message, Exception? exception = null)
    {
        Errors.Add(message);
        if (exception != null)
        {
            Exceptions.Add(exception);
        }
    }
}
