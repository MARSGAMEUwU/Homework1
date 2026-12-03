namespace MiniHttpServer.ORM;

/// <summary>Ошибка при работе ORM (в том числе ошибка выполнения SQL в базе данных).</summary>
public class OrmException : Exception
{
    public OrmException(string message)
        : base(message)
    {
    }

    public OrmException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>Модель не удалось сопоставить с таблицей или значение не удалось преобразовать в тип свойства.</summary>
public sealed class OrmMappingException : OrmException
{
    public OrmMappingException(string message)
        : base(message)
    {
    }

    public OrmMappingException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }
}
