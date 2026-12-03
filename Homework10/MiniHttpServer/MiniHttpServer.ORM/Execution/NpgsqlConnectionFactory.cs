using System.Collections.Concurrent;
using System.Data.Common;
using Npgsql;

namespace MiniHttpServer.ORM.Execution;

/// <summary>
/// Подключения к PostgreSQL через <see cref="NpgsqlDataSource"/>. Источники данных (а значит, и пулы соединений)
/// кэшируются по строке подключения, поэтому создание нескольких <see cref="OrmContext"/> с одной строкой
/// не порождает новых пулов.
/// </summary>
public sealed class NpgsqlConnectionFactory : IDbConnectionFactory
{
    private static readonly ConcurrentDictionary<string, NpgsqlDataSource> DataSources = new();

    private readonly NpgsqlDataSource _dataSource;

    /// <exception cref="ArgumentException">Строка подключения пуста или имеет неверный формат.</exception>
    public NpgsqlConnectionFactory(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _dataSource = DataSources.GetOrAdd(connectionString, static value => NpgsqlDataSource.Create(value));
    }

    public DbConnection CreateConnection() => _dataSource.CreateConnection();
}
