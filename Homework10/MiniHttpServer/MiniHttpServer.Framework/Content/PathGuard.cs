namespace MiniHttpServer.Framework.Content;

/// <summary>
/// Защита от выхода за пределы корневого каталога (path traversal).
/// Используется при раздаче статических файлов и при поиске шаблонов.
/// </summary>
public static class PathGuard
{
    /// <summary>
    /// Преобразует URL-путь (или относительный путь) в полный путь внутри <paramref name="rootDirectory"/>.
    /// </summary>
    /// <returns>false, если путь выходит за пределы корня или содержит недопустимые символы.</returns>
    public static bool TryResolve(string rootDirectory, string relativePath, out string fullPath)
    {
        fullPath = string.Empty;

        if (string.IsNullOrWhiteSpace(rootDirectory) || relativePath == null)
        {
            return false;
        }

        if (relativePath.Contains('\0'))
        {
            return false;
        }

        try
        {
            string root = Path.GetFullPath(rootDirectory);
            string rootWithSeparator = root.EndsWith(Path.DirectorySeparatorChar)
                ? root
                : root + Path.DirectorySeparatorChar;

            string relative = relativePath.TrimStart('/', '\\');
            string candidate = Path.GetFullPath(Path.Combine(root, relative));

            StringComparison comparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            bool isRoot = string.Equals(candidate.TrimEnd(Path.DirectorySeparatorChar), root.TrimEnd(Path.DirectorySeparatorChar), comparison);
            if (!isRoot && !candidate.StartsWith(rootWithSeparator, comparison))
            {
                return false;
            }

            fullPath = candidate;
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException)
        {
            return false;
        }
    }
}
