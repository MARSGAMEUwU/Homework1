using MiniHttpServer.ORM.Mapping;

namespace MiniHttpServer.ORM.Sql;

/// <summary>
/// Формирует SQL-команды CRUD для PostgreSQL. Не обращается к базе данных: на входе — имя таблицы,
/// описание модели и объект, на выходе — <see cref="SqlCommandSpec"/> (текст + параметры).
/// Имена идентификаторов проходят проверку и экранируются, значения всегда уходят параметрами.
/// </summary>
public sealed class SqlBuilder
{
    private readonly OrmNamingPolicy _policy;

    public SqlBuilder(OrmNamingPolicy policy = OrmNamingPolicy.LowerCase)
    {
        _policy = policy;
    }

    /// <summary><c>SELECT * FROM "t" ORDER BY "id"</c> (ORDER BY — если в модели есть Id: порядок строк стабилен после UPDATE).</summary>
    public SqlCommandSpec BuildSelectAll(string tableName, EntityMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        string table = SqlIdentifier.Quote(tableName, _policy);
        string text = $"SELECT * FROM {table}";
        if (metadata.Key != null)
        {
            text += $" ORDER BY {Quote(metadata.KeyColumnName)}";
        }

        return new SqlCommandSpec(text);
    }

    /// <summary><c>SELECT * FROM "t" WHERE "id" = @id</c></summary>
    public SqlCommandSpec BuildSelectById(string tableName, EntityMetadata metadata, int id)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        string table = SqlIdentifier.Quote(tableName, _policy);
        string key = metadata.KeyColumnName;
        return new SqlCommandSpec(
            $"SELECT * FROM {table} WHERE {Quote(key)} = @{key}",
            new[] { new SqlParameterValue(key, id) });
    }

    /// <summary>
    /// <c>INSERT INTO "t" ("name", ...) VALUES (@name, ...)</c>. Id не включается, пока равен 0
    /// (его создаёт база данных). Если вставлять нечего — <c>INSERT INTO "t" DEFAULT VALUES</c>.
    /// </summary>
    public SqlCommandSpec BuildInsert(string tableName, EntityMetadata metadata, object entity)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(entity);

        string table = SqlIdentifier.Quote(tableName, _policy);

        var columns = new List<string>();
        var parameters = new List<SqlParameterValue>();

        foreach (ColumnMap column in metadata.Columns)
        {
            object? value = column.GetValue(entity);

            if (column.IsKey && value is int keyValue && keyValue == 0)
            {
                continue;
            }

            columns.Add(Quote(column.ColumnName));
            parameters.Add(new SqlParameterValue(column.ColumnName, DbValueConverter.ToDbValue(value)));
        }

        if (columns.Count == 0)
        {
            return new SqlCommandSpec($"INSERT INTO {table} DEFAULT VALUES");
        }

        string names = string.Join(", ", columns);
        string placeholders = string.Join(", ", parameters.Select(parameter => "@" + parameter.Name));
        return new SqlCommandSpec($"INSERT INTO {table} ({names}) VALUES ({placeholders})", parameters);
    }

    /// <summary>
    /// <c>UPDATE "t" SET "name" = @name, ... WHERE "id" = @id</c>. Столбец Id в SET никогда не попадает.
    /// </summary>
    /// <exception cref="OrmException">В модели нет ни одного столбца, кроме Id.</exception>
    public SqlCommandSpec BuildUpdate(string tableName, EntityMetadata metadata, int id, object entity)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(entity);

        string table = SqlIdentifier.Quote(tableName, _policy);

        var assignments = new List<string>();
        var parameters = new List<SqlParameterValue>();

        foreach (ColumnMap column in metadata.NonKeyColumns)
        {
            assignments.Add($"{Quote(column.ColumnName)} = @{column.ColumnName}");
            parameters.Add(new SqlParameterValue(column.ColumnName, DbValueConverter.ToDbValue(column.GetValue(entity))));
        }

        if (assignments.Count == 0)
        {
            throw new OrmException($"В модели {metadata.EntityType.Name} нет столбцов для изменения (кроме Id).");
        }

        string key = metadata.KeyColumnName;
        parameters.Add(new SqlParameterValue(key, id));

        return new SqlCommandSpec(
            $"UPDATE {table} SET {string.Join(", ", assignments)} WHERE {Quote(key)} = @{key}",
            parameters);
    }

    /// <summary><c>DELETE FROM "t" WHERE "id" = @id</c></summary>
    public SqlCommandSpec BuildDelete(string tableName, int id)
    {
        string table = SqlIdentifier.Quote(tableName, _policy);
        string key = SqlIdentifier.ApplyPolicy(EntityMetadata.KeyPropertyName, _policy);
        return new SqlCommandSpec(
            $"DELETE FROM {table} WHERE {Quote(key)} = @{key}",
            new[] { new SqlParameterValue(key, id) });
    }

    private static string Quote(string name) => "\"" + name + "\"";
}
