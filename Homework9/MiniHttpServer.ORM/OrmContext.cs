using System.Data.Common;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Npgsql;

namespace MiniHttpServer.ORM;

/// <summary>Выполняет операции с таблицами PostgreSQL.</summary>
public sealed class OrmContext : IOrmContext
{
    private readonly string _connectionString;

    /// <summary>Создаёт контекст с указанной строкой подключения.</summary>
    public OrmContext(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<T>> GetAllAsync<T>(
        string tableName, CancellationToken cancellationToken = default)
        where T : class, new()
        => SelectAsync<T>(tableName, null, cancellationToken);

    /// <inheritdoc />
    public async Task<T?> GetByIdAsync<T>(string tableName, int id, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        var rows = await SelectAsync<T>(tableName, id, cancellationToken);
        return rows.SingleOrDefault();
    }

    private async Task<IReadOnlyList<T>> SelectAsync<T>(string tableName, int? id, CancellationToken cancellationToken)
        where T : class, new()
    {
        string sql = $"SELECT * FROM {EscapeIdentifier(tableName)}";
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        if (id.HasValue)
        {
            command.CommandText += " WHERE \"Id\" = @id";
            command.Parameters.AddWithValue("id", id.Value);
        }
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        return await ReadRowsAsync<T>(reader, cancellationToken);
    }

    internal static async Task<IReadOnlyList<T>> ReadRowsAsync<T>(DbDataReader reader, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        var properties = typeof(T).GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(p => p.SetMethod?.IsPublic == true && p.GetIndexParameters().Length == 0)
            .ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
        var columns = new List<(int Ordinal, PropertyInfo Property)>();
        for (int i = 0; i < reader.FieldCount; i++)
        {
            if (properties.TryGetValue(reader.GetName(i), out var property))
                columns.Add((i, property));
        }

        var rows = new List<T>();
        while (await reader.ReadAsync(cancellationToken))
        {
            var entity = new T();
            foreach (var (ordinal, property) in columns)
            {
                object value = reader.GetValue(ordinal);
                Type type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                if (value is DBNull)
                {
                    if (!type.IsValueType || type != property.PropertyType)
                        property.SetValue(entity, null);
                    continue;
                }

                if (!type.IsInstanceOfType(value))
                    value = type.IsEnum ? Enum.ToObject(type, value)
                        : Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
                property.SetValue(entity, value);
            }
            rows.Add(entity);
        }
        return rows;
    }

    internal static string EscapeIdentifier(string identifier)
    {
        if (string.IsNullOrEmpty(identifier) || !Regex.IsMatch(identifier, @"\A[A-Za-z_][A-Za-z0-9_]*\z"))
            throw new ArgumentException("Недопустимое имя SQL-идентификатора.", nameof(identifier));
        return $"\"{identifier}\"";
    }

    /// <inheritdoc />
    public async Task<int> InsertAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);
        string table = EscapeIdentifier(tableName);
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        // У identity и serial значение Id формирует PostgreSQL.
        const string idQuery = """
            SELECT EXISTS (
                SELECT 1 FROM pg_catalog.pg_attribute
                WHERE attrelid = pg_catalog.to_regclass(@table) AND attname = 'Id'
                  AND NOT attisdropped AND (attidentity <> '' OR atthasdef)
            )
            """;
        await using var checkId = new NpgsqlCommand(idQuery, connection);
        checkId.Parameters.AddWithValue("table", table);
        bool generatedId = (bool)(await checkId.ExecuteScalarAsync(cancellationToken))!;

        await using var command = connection.CreateCommand();
        SetInsertCommand(command, table, entity, generatedId);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    internal static void SetInsertCommand(NpgsqlCommand command, string table, object entity, bool generatedId)
    {
        var fields = BindFields(command, entity, generatedId);
        command.CommandText = fields.Count == 0
            ? $"INSERT INTO {table} DEFAULT VALUES"
            : $"INSERT INTO {table} ({string.Join(", ", fields.Select(f => f.Column))}) " +
              $"VALUES ({string.Join(", ", fields.Select(f => f.Parameter))})";
    }

    private static List<(string Column, string Parameter)> BindFields(NpgsqlCommand command, object entity, bool skipId)
    {
        var fields = new List<(string, string)>();
        foreach (var property in entity.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
        {
            if (property.GetMethod?.IsPublic != true || property.GetIndexParameters().Length != 0 ||
                (skipId && property.Name == "Id"))
                continue;

            string parameter = "p" + fields.Count;
            object? value = property.GetValue(entity);
            if (value is Enum number)
                value = Convert.ChangeType(number, Enum.GetUnderlyingType(number.GetType()));
            command.Parameters.AddWithValue(parameter, value ?? DBNull.Value);
            fields.Add((EscapeIdentifier(property.Name), "@" + parameter));
        }
        return fields;
    }

    /// <inheritdoc />
    public async Task<int> UpdateAsync<T>(string tableName, int id, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);
        string table = EscapeIdentifier(tableName);
        await using var connection = new NpgsqlConnection(_connectionString);
        await using var command = connection.CreateCommand();
        SetUpdateCommand(command, table, id, entity);
        await connection.OpenAsync(cancellationToken);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    internal static void SetUpdateCommand(NpgsqlCommand command, string table, int id, object entity)
    {
        var fields = BindFields(command, entity, skipId: true);
        if (fields.Count == 0)
            throw new ArgumentException("У модели нет полей для обновления.", nameof(entity));

        string assignments = string.Join(", ", fields.Select(f => $"{f.Column} = {f.Parameter}"));
        command.CommandText = $"UPDATE {table} SET {assignments} WHERE \"Id\" = @id";
        command.Parameters.AddWithValue("id", id);
    }

    /// <inheritdoc />
    public async Task<int> DeleteAsync(string tableName, int id, CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await using var command = connection.CreateCommand();
        SetDeleteCommand(command, EscapeIdentifier(tableName), id);
        await connection.OpenAsync(cancellationToken);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    internal static void SetDeleteCommand(NpgsqlCommand command, string table, int id)
    {
        command.CommandText = $"DELETE FROM {table} WHERE \"Id\" = @id";
        command.Parameters.AddWithValue("id", id);
    }
}
