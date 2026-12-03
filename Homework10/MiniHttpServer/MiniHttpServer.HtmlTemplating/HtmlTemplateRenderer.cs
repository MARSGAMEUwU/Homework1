using System.Text;
using MiniHttpServer.HtmlTemplating.Parsing;

namespace MiniHttpServer.HtmlTemplating;

/// <summary>
/// Реализация HTML-шаблонизатора.
/// </summary>
/// <remarks>
/// Синтаксис:
/// <list type="bullet">
/// <item><description><c>${Property}</c>, <c>${User.Name}</c> — подстановка значения (с HTML-кодированием);</description></item>
/// <item><description><c>$if(Flag)</c> … <c>$else</c> … <c>$endif</c> — условие, поддерживается <c>$if(!Flag)</c>;</description></item>
/// <item><description><c>$foreach(var item in Items)</c> … <c>$endfor</c> — цикл;</description></item>
/// <item><description><c>$${</c> — экранирование: выводится литерал <c>${</c> (удобно для JavaScript-шаблонов).</description></item>
/// </list>
/// Класс не хранит состояния между вызовами и потокобезопасен.
/// </remarks>
public sealed class HtmlTemplateRenderer : IHtmlTemplateRenderer
{
    /// <inheritdoc />
    /// <exception cref="TemplateSyntaxException">Шаблон содержит синтаксическую ошибку.</exception>
    /// <exception cref="TemplateRenderException">Не удалось получить значение из модели.</exception>
    public string RenderFromString(string htmlTemplate, object dataModel)
    {
        ArgumentNullException.ThrowIfNull(htmlTemplate);
        ArgumentNullException.ThrowIfNull(dataModel);

        if (htmlTemplate.Length == 0)
        {
            return string.Empty;
        }

        IReadOnlyList<TemplateNode> nodes = TemplateParser.Parse(htmlTemplate);
        return new TemplateEvaluator(dataModel).Render(nodes, htmlTemplate.Length + 256);
    }

    /// <inheritdoc />
    public string RenderFromFile(string filePath, object dataModel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(dataModel);

        string template = File.ReadAllText(filePath, Encoding.UTF8);
        return RenderFromString(template, dataModel);
    }

    /// <inheritdoc />
    public string RenderToFile(string inputFilePath, string outputFilePath, object dataModel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(outputFilePath);

        string result = RenderFromFile(inputFilePath, dataModel);

        string? directory = Path.GetDirectoryName(Path.GetFullPath(outputFilePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(outputFilePath, result, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return result;
    }
}
