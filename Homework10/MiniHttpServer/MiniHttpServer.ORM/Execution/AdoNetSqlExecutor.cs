using System.Data.Common;
using MiniHttpServer.ORM.Mapping;
using MiniHttpServer.ORM.Sql;

namespace MiniHttpServer.ORM.Execution;

/// <summary>
/// Выполнение SQL через ADO.NET (<see cref="DbConnection"/>, <see cref="DbCommand"/>, <see cref="DbDataReader"/>).
/// Подключение открывается на одну команду и сразу возвращается в пул. Ошибки базы данных
/// оборачиваются в <see cref="OrmException"/>; подробности остаются во внутреннем исключении (для журнала).
/// </summary>
public sealed class AdoNetSqlExecutor : ISqlExecutor
{
    private readonly IDbConnectionFactory _connections;
    private readonly int _commandTimeoutSeconds;

    public AdoNetSqlExecutor(IDbConnectionFactory connections, int commandTimeoutSeconds = 30)
    {
        _connections = connections ?? throw new ArgumentNullException(nameof(connections));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(commandTimeoutSeconds);
        _commandTimeoutSeconds = commandTimeoutSeconds;
    }

    public async Task<int> ExecuteNonQueryAsync(SqlCommandSpec command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        try
        {
            await using DbConnection connection = _connections.CreateConnection();
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using DbCommand dbCommand = CreateCommand(connection, command);
            return await dbCommand.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbException ex)
        {
            throw new OrmException("Не удалось выполнить SQL-команду.", ex);
        }
    }

    public async Task<IReadOnlyList<T>> QueryAsync<T>(
        SqlCommandSpec command,
        EntityMetadata metadata,
        CancellationToken cancellationToken = default)
        where T : class, new()
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(metadata);

        try
        {
            await using DbConnection connection = _connections.CreateConnection();
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using DbCommand dbCommand = CreateCommand(connection, command);
            await using DbDataReader reader = await dbCommand.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

            var entityReader = new EntityReader<T>(metadata, reader);
            var result = new List<T>();

            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                result.Add(entityReader.Read(reader));
            }

            return result;
        }
        catch (DbException ex)
        {
            throw new OrmException("Не удалось выполнить SQL-запрос.", ex);
        }
    }

    private DbCommand CreateCommand(DbConnection connection, SqlCommandSpec spec)
    {
        DbCommand command = connection.CreateCommand();
        command.CommandText = spec.Text;
        command.CommandTimeout = _commandTimeoutSeconds;

        foreach (SqlParameterValue value in spec.Parameters)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = value.Name;
            parameter.Value = value.Value ?? DBNull.Value;
            command.Parameters.Add(parameter);
        }

        return command;
    }
}
