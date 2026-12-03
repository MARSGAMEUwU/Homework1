namespace MiniHttpServer.Services;

/// <summary>Не удалось отправить письмо. Внутреннее исключение содержит подробности только для журнала.</summary>
public sealed class EmailSendException : Exception
{
    public EmailSendException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
