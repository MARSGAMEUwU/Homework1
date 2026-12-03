namespace MiniHttpServer.Framework.Routing;

/// <summary>Вспомогательные функции для работы с путём запроса и базовым путём сервера.</summary>
public static class RequestPath
{
    /// <summary>Приводит базовый путь к виду "" или "/segment" (без завершающего слэша).</summary>
    public static string NormalizeBasePath(string? basePath)
    {
        string trimmed = (basePath ?? string.Empty).Trim().Trim('/');
        return trimmed.Length == 0 ? string.Empty : "/" + trimmed;
    }

    /// <summary>
    /// Убирает базовый путь из начала пути запроса:
    /// "/connection/test/index" при базовом "/connection" превращается в "/test/index".
    /// </summary>
    public static string StripBasePath(string path, string basePath)
    {
        string normalizedPath = string.IsNullOrEmpty(path) ? "/" : (path.StartsWith('/') ? path : "/" + path);
        string normalizedBase = NormalizeBasePath(basePath);

        if (normalizedBase.Length == 0)
        {
            return normalizedPath;
        }

        if (normalizedPath.Equals(normalizedBase, StringComparison.OrdinalIgnoreCase))
        {
            return "/";
        }

        if (normalizedPath.StartsWith(normalizedBase + "/", StringComparison.OrdinalIgnoreCase))
        {
            return normalizedPath.Substring(normalizedBase.Length);
        }

        return normalizedPath;
    }

    /// <summary>Кодирует каждый сегмент пути для безопасной подстановки в заголовок Location.</summary>
    public static string EncodePath(string path)
    {
        return string.Join("/", path.Split('/').Select(Uri.EscapeDataString));
    }
}
