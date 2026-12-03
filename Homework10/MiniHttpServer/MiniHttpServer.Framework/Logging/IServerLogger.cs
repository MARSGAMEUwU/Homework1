namespace MiniHttpServer.Framework.Logging;

/// <summary>Минимальный контракт журнала работы сервера.</summary>
public interface IServerLogger
{
    void Info(string message);

    void Warning(string message);

    void Error(string message, Exception? exception = null);
}
