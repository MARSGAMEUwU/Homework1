namespace MiniHttpServer.HtmlTemplating.UnitTests;

/// <summary>Проверки исключений, не зависящие от версии MSTest (API Assert.Throws менялся между версиями).</summary>
internal static class AssertEx
{
    public static T Throws<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T ex)
        {
            return ex;
        }
        catch (Exception ex)
        {
            throw new AssertFailedException(
                $"Ожидалось исключение {typeof(T).Name}, но выброшено {ex.GetType().Name}: {ex.Message}");
        }

        throw new AssertFailedException($"Ожидалось исключение {typeof(T).Name}, но оно не было выброшено.");
    }
}
