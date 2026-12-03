namespace MiniHttpServer.Framework.Logging;

/// <summary>Журнал, который ничего не делает. Используется по умолчанию и в тестах.</summary>
public sealed class NullServerLogger : IServerLogger
{
    public static NullServerLogger Instance { get; } = new();

    private NullServerLogger()
    {
    }

    public void Info(string message)
    {
    }

    public void Warning(string message)
    {
    }

    public void Error(string message, Exception? exception = null)
    {
    }
}
