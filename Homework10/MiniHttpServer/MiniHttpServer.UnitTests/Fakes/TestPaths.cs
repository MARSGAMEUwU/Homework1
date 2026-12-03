namespace MiniHttpServer.UnitTests.Fakes;

/// <summary>Поиск файлов приложения для тестов (шаблоны лежат в исходной папке проекта MiniHttpServer).</summary>
public static class TestPaths
{
    public static string TemplatesDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            string candidate = Path.Combine(directory.FullName, "MiniHttpServer", "Templates");
            if (File.Exists(Path.Combine(candidate, "User", "List.html")))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Не найдена папка MiniHttpServer/Templates.");
    }
}
