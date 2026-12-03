namespace MiniHttpServer.ORM.Sql;

/// <summary>Значение SQL-параметра. Имя хранится без префикса «@».</summary>
public sealed record SqlParameterValue(string Name, object? Value);

/// <summary>
/// Готовая SQL-команда: текст и параметры. Строится без обращения к базе данных,
/// поэтому формирование SQL проверяется обычными модульными тестами.
/// </summary>
public sealed class SqlCommandSpec
{
    public SqlCommandSpec(string text, IReadOnlyList<SqlParameterValue>? parameters = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        Text = text;
        Parameters = parameters ?? Array.Empty<SqlParameterValue>();
    }

    /// <summary>Текст команды с параметрами вида <c>@name</c>.</summary>
    public string Text { get; }

    /// <summary>Значения параметров.</summary>
    public IReadOnlyList<SqlParameterValue> Parameters { get; }

    public override string ToString() => Text;
}
