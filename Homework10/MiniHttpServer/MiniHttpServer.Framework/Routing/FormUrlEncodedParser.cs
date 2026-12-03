namespace MiniHttpServer.Framework.Routing;

/// <summary>Разбирает строки вида a=1&amp;b=%D0%90+B (query и тело application/x-www-form-urlencoded).</summary>
public static class FormUrlEncodedParser
{
    /// <summary>
    /// Возвращает словарь параметров (имена нечувствительны к регистру).
    /// При повторении имени сохраняется первое значение.
    /// </summary>
    public static Dictionary<string, string> Parse(string? text)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrEmpty(text))
        {
            return result;
        }

        foreach (string pair in text.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            int separator = pair.IndexOf('=');
            string rawName = separator < 0 ? pair : pair.Substring(0, separator);
            string rawValue = separator < 0 ? string.Empty : pair.Substring(separator + 1);

            string name = Decode(rawName);
            if (name.Length == 0)
            {
                continue;
            }

            result.TryAdd(name, Decode(rawValue));
        }

        return result;
    }

    private static string Decode(string value)
    {
        return Uri.UnescapeDataString(value.Replace('+', ' '));
    }
}
