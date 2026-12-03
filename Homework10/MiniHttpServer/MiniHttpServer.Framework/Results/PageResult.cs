using MiniHttpServer.Framework.Context;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.Results;

/// <summary>
/// HTML-страница, сформированная шаблонизатором из файла шаблона и модели данных.
/// Запись в ответ делегируется <see cref="HtmlResult"/>, поэтому логика работы с потоком не дублируется.
/// </summary>
public sealed class PageResult : IHttpResult
{
    private readonly IHtmlTemplateRenderer _renderer;

    public PageResult(string templatePath, object model, IHtmlTemplateRenderer renderer, int statusCode = 200)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(templatePath);
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(renderer);
        ResponseWriter.ValidateStatusCode(statusCode);

        TemplatePath = templatePath;
        Model = model;
        StatusCode = statusCode;
        _renderer = renderer;
    }

    /// <summary>Полный путь к файлу шаблона.</summary>
    public string TemplatePath { get; }

    public object Model { get; }

    public int StatusCode { get; }

    public Task ExecuteAsync(IHttpResponse response, CancellationToken cancellationToken = default)
    {
        string html = _renderer.RenderFromFile(TemplatePath, Model);
        return new HtmlResult(html, StatusCode).ExecuteAsync(response, cancellationToken);
    }
}
