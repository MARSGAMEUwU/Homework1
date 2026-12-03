namespace MiniHttpServer.ORM;

/// <summary>Как имена таблиц и свойств превращаются в имена SQL-идентификаторов.</summary>
public enum OrmNamingPolicy
{
    /// <summary>
    /// Имя приводится к нижнему регистру: Users → users, Name → name. Это совпадает с поведением PostgreSQL
    /// для имён без кавычек, поэтому таблицы, созданные как <c>CREATE TABLE Users</c>, находятся без лишних усилий.
    /// </summary>
    LowerCase = 0,

    /// <summary>Имя используется как есть (в кавычках, с учётом регистра): Users → "Users".</summary>
    AsIs = 1
}

/// <summary>Настройки <see cref="OrmContext"/>.</summary>
public sealed class OrmOptions
{
    /// <summary>Правило получения имён таблиц и столбцов. По умолчанию — нижний регистр.</summary>
    public OrmNamingPolicy NamingPolicy { get; set; } = OrmNamingPolicy.LowerCase;

    /// <summary>Максимальная длительность одной SQL-команды в секундах.</summary>
    public int CommandTimeoutSeconds { get; set; } = 30;
}
