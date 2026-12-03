namespace MiniHttpServer.Framework.Content;

/// <summary>Определяет MIME-тип файла по его расширению.</summary>
public interface IMimeTypeProvider
{
    /// <summary>MIME-тип без параметров, например text/html. Для неизвестных расширений — application/octet-stream.</summary>
    string GetMimeType(string pathOrExtension);

    /// <summary>Значение заголовка Content-Type: для текстовых типов добавляется charset=utf-8.</summary>
    string GetContentType(string pathOrExtension);
}
