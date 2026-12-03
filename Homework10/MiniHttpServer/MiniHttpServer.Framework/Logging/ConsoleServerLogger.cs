namespace MiniHttpServer.Framework.Logging;

/// <summary>Пишет сообщения журнала в консоль через Console.WriteLine().</summary>
public sealed class ConsoleServerLogger : IServerLogger
{
    public void Info(string message) => Write("INFO ", message);

    public void Warning(string message) => Write("WARN ", message);

    public void Error(string message, Exception? exception = null)
    {
        Write("ERROR", exception == null ? message : message + Environment.NewLine + exception);
    }

    private static void Write(string level, string message)
    {
        // Одна строка — один вызов Console.WriteLine: вывод из разных потоков не перемешивается.
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] [{level}] {message}");
    }
}
