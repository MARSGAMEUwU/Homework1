using System.Collections.Concurrent;

namespace MiniHttpServer.Framework.Content;

/// <summary>
/// Таблица соответствия расширений файлов и MIME-типов.
/// Новые типы добавляются через <see cref="Register"/> без изменения кода обработчиков.
/// </summary>
public sealed class MimeTypeProvider : IMimeTypeProvider
{
    /// <summary>MIME-тип для неизвестных расширений.</summary>
    public const string DefaultMimeType = "application/octet-stream";

    private static readonly Dictionary<string, string> BuiltIn = new(StringComparer.OrdinalIgnoreCase)
    {
        [".html"] = "text/html",
        [".htm"] = "text/html",
        [".css"] = "text/css",
        [".js"] = "text/javascript",
        [".mjs"] = "text/javascript",
        [".json"] = "application/json",
        [".map"] = "application/json",
        [".webmanifest"] = "application/manifest+json",
        [".xml"] = "application/xml",
        [".txt"] = "text/plain",
        [".md"] = "text/markdown",
        [".csv"] = "text/csv",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".avif"] = "image/avif",
        [".bmp"] = "image/bmp",
        [".svg"] = "image/svg+xml",
        [".ico"] = "image/x-icon",
        [".woff"] = "font/woff",
        [".woff2"] = "font/woff2",
        [".ttf"] = "font/ttf",
        [".otf"] = "font/otf",
        [".eot"] = "application/vnd.ms-fontobject",
        [".mp3"] = "audio/mpeg",
        [".ogg"] = "audio/ogg",
        [".wav"] = "audio/wav",
        [".mp4"] = "video/mp4",
        [".webm"] = "video/webm",
        [".pdf"] = "application/pdf",
        [".zip"] = "application/zip",
        [".wasm"] = "application/wasm"
    };

    private readonly ConcurrentDictionary<string, string> _types = new(BuiltIn, StringComparer.OrdinalIgnoreCase);

    /// <summary>Добавляет или заменяет соответствие расширения и MIME-типа.</summary>
    public void Register(string extension, string mimeType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extension);
        ArgumentException.ThrowIfNullOrWhiteSpace(mimeType);

        _types[NormalizeExtension(extension)] = mimeType.Trim();
    }

    /// <inheritdoc />
    public string GetMimeType(string pathOrExtension)
    {
        if (string.IsNullOrWhiteSpace(pathOrExtension))
        {
            return DefaultMimeType;
        }

        string extension = NormalizeExtension(pathOrExtension);
        return _types.TryGetValue(extension, out string? mimeType) ? mimeType : DefaultMimeType;
    }

    /// <inheritdoc />
    public string GetContentType(string pathOrExtension)
    {
        string mimeType = GetMimeType(pathOrExtension);
        return IsTextual(mimeType) ? mimeType + "; charset=utf-8" : mimeType;
    }

    private static bool IsTextual(string mimeType)
    {
        return mimeType.StartsWith("text/", StringComparison.OrdinalIgnoreCase)
            || mimeType is "application/json" or "application/xml" or "application/manifest+json" or "image/svg+xml";
    }

    private static string NormalizeExtension(string pathOrExtension)
    {
        string trimmed = pathOrExtension.Trim();

        // ".css" и "css" трактуем как расширение, всё остальное — как путь к файлу.
        if (trimmed.IndexOfAny(new[] { '/', '\\', '.' }) < 0)
        {
            return "." + trimmed;
        }

        return Path.GetExtension(trimmed);
    }
}
