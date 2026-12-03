namespace MiniHttpServer.HtmlTemplating;

/// <summary>Базовое исключение шаблонизатора.</summary>
public class TemplateException : Exception
{
    public TemplateException(string message, int line = 0, Exception? innerException = null)
        : base(line > 0 ? $"{message} (строка {line})" : message, innerException)
    {
        Line = line;
    }

    /// <summary>Номер строки шаблона (с 1), к которой относится ошибка; 0 — неизвестно.</summary>
    public int Line { get; }
}

/// <summary>Синтаксическая ошибка в шаблоне: незакрытый блок, лишний $endif и т. п.</summary>
public sealed class TemplateSyntaxException : TemplateException
{
    public TemplateSyntaxException(string message, int line)
        : base(message, line)
    {
    }
}

/// <summary>Ошибка при вычислении шаблона: свойство не найдено, значение не является коллекцией и т. п.</summary>
public sealed class TemplateRenderException : TemplateException
{
    public TemplateRenderException(string message, int line, Exception? innerException = null)
        : base(message, line, innerException)
    {
    }
}
