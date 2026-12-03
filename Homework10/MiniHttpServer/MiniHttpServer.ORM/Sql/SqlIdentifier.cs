using System.Text.RegularExpressions;

namespace MiniHttpServer.ORM.Sql;

/// <summary>
/// Проверка и экранирование SQL-идентификаторов (таблиц и столбцов).
/// Имена нельзя передать через SQL-параметр, поэтому они проходят строгую проверку и заключаются в двойные кавычки.
/// </summary>
public static class SqlIdentifier
{
    /// <summary>Максимальная длина одной части имени в PostgreSQL (NAMEDATALEN − 1).</summary>
    public const int MaxPartLength = 63;

    // \z, а не $: «$» допускает завершающий перевод строки.
    private static readonly Regex PartPattern =
        new(@"^[A-Za-z_][A-Za-z0-9_]*\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>Допустимо ли имя: «table» или «schema.table», латинские буквы, цифры и «_», до 63 символов в части.</summary>
    public static bool IsValid(string? identifier)
    {
        if (string.IsNullOrEmpty(identifier))
        {
            return false;
        }

        string[] parts = identifier.Split('.');
        return parts.Length <= 2 && parts.All(IsValidPart);
    }

    /// <summary>Допустима ли одна часть имени (без точек).</summary>
    public static bool IsValidPart(string? part)
    {
        return !string.IsNullOrEmpty(part)
            && part.Length <= MaxPartLength
            && PartPattern.IsMatch(part);
    }

    /// <summary>Применяет правило именования к одной части идентификатора.</summary>
    public static string ApplyPolicy(string part, OrmNamingPolicy policy)
    {
        return policy == OrmNamingPolicy.LowerCase ? part.ToLowerInvariant() : part;
    }

    /// <summary>
    /// Проверяет идентификатор и возвращает его в двойных кавычках: <c>users</c> → <c>"users"</c>,
    /// <c>public.users</c> → <c>"public"."users"</c>.
    /// </summary>
    /// <exception cref="ArgumentException">Недопустимое имя.</exception>
    public static string Quote(string? identifier, OrmNamingPolicy policy = OrmNamingPolicy.LowerCase)
    {
        if (!IsValid(identifier))
        {
            throw new ArgumentException("Недопустимое имя SQL-идентификатора.", nameof(identifier));
        }

        return string.Join(".", identifier!.Split('.').Select(part => "\"" + ApplyPolicy(part, policy) + "\""));
    }
}
