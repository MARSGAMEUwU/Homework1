namespace MiniHttpServer.Models;

/// <summary>Проверка данных пользователя до обращения к базе данных (границы совпадают с ограничениями таблицы users).</summary>
public static class UserValidator
{
    public const int MaxNameLength = 100;
    public const int MaxEmailLength = 255;
    public const int MinAge = 0;
    public const int MaxAge = 150;

    /// <summary>Возвращает текст ошибки или <c>null</c>, если данные корректны.</summary>
    public static string? Validate(string? name, string? email, int age)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Укажите имя.";
        }

        if (name.Trim().Length > MaxNameLength)
        {
            return $"Имя не длиннее {MaxNameLength} символов.";
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            return "Укажите email.";
        }

        string trimmedEmail = email.Trim();
        if (trimmedEmail.Length > MaxEmailLength)
        {
            return $"Email не длиннее {MaxEmailLength} символов.";
        }

        int at = trimmedEmail.IndexOf('@');
        if (at <= 0 || at != trimmedEmail.LastIndexOf('@') || at == trimmedEmail.Length - 1 || trimmedEmail.Contains(' '))
        {
            return "Email должен иметь вид name@domain.";
        }

        if (age < MinAge || age > MaxAge)
        {
            return $"Возраст должен быть от {MinAge} до {MaxAge}.";
        }

        return null;
    }
}
