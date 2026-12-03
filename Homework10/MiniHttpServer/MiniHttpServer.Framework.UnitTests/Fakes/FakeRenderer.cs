using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.UnitTests.Fakes;

/// <summary>Подставной шаблонизатор: запоминает вызовы и возвращает заранее заданный HTML.</summary>
public sealed class FakeRenderer : IHtmlTemplateRenderer
{
    public string Html { get; set; } = "<p>rendered</p>";

    public Exception? ExceptionToThrow { get; set; }

    public string? LastFilePath { get; private set; }

    public object? LastModel { get; private set; }

    public int Calls { get; private set; }

    public string RenderFromFile(string filePath, object dataModel)
    {
        Calls++;
        LastFilePath = filePath;
        LastModel = dataModel;

        if (ExceptionToThrow != null)
        {
            throw ExceptionToThrow;
        }

        return Html;
    }

    public string RenderFromString(string htmlTemplate, object dataModel) => throw new NotSupportedException();

    public string RenderToFile(string inputFilePath, string outputFilePath, object dataModel) => throw new NotSupportedException();
}
