using MiniHttpServer.ORM.Execution;
using MiniHttpServer.ORM.Mapping;
using MiniHttpServer.ORM.Sql;

namespace MiniHttpServer.ORM;

/// <summary>
/// Универсальная мини-ORM для PostgreSQL: CRUD-операции над любой простой моделью.
/// Логика разделена на отдельные компоненты: <see cref="EntityMetadata"/> (Reflection),
/// <see cref="SqlBuilder"/> (текст SQL), <see cref="ISqlExecutor"/> (ADO.NET), <see cref="EntityReader{T}"/> (маппинг строк).
/// Объект потокобезопасен и не хранит соединений, поэтому его можно зарегистрировать как singleton.
/// </summary>
public sealed class OrmContext : IOrmContext
{
    private readonly ISqlExecutor _executor;
    private readonly SqlBuilder _builder;
    private readonly OrmNamingPolicy _policy;

    /// <summary>Создаёт контекст для базы данных PostgreSQL. Подключение к базе откроется при первой операции.</summary>
    /// <param name="connectionString">Строка подключения Npgsql, например <c>Host=localhost;Database=orisdb;Username=postgres</c>.</param>
    /// <param name="options">Настройки (по умолчанию — имена в нижнем регистре).</param>
    /// <exception cref="ArgumentException">Строка подключения не задана или имеет неверный формат.</exception>
    public OrmContext(string connectionString, OrmOptions? options = null)
        : this(CreateExecutor(connectionString, options), options)
    {
    }

    /// <summary>Создаёт контекст с собственным исполнителем команд (например, для тестов).</summary>
    public OrmContext(ISqlExecutor executor, OrmOptions? options = null)
    {
        _executor = executor ?? throw new ArgumentNullException(nameof(executor));
        _policy = (options ?? new OrmOptions()).NamingPolicy;
        _builder = new SqlBuilder(_policy);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<T>> GetAllAsync<T>(string tableName, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        EntityMetadata metadata = EntityMetadataProvider.Get<T>(_policy);
        SqlCommandSpec command = _builder.BuildSelectAll(tableName, metadata);
        return await _executor.QueryAsync<T>(command, metadata, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<T?> GetByIdAsync<T>(string tableName, int id, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        EntityMetadata metadata = EntityMetadataProvider.Get<T>(_policy);
        SqlCommandSpec command = _builder.BuildSelectById(tableName, metadata, id);
        IReadOnlyList<T> rows = await _executor.QueryAsync<T>(command, metadata, cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0];
    }

    /// <inheritdoc />
    public async Task<int> InsertAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        EntityMetadata metadata = EntityMetadataProvider.Get(entity.GetType(), _policy);
        SqlCommandSpec command = _builder.BuildInsert(tableName, metadata, entity);
        return await _executor.ExecuteNonQueryAsync(command, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> UpdateAsync<T>(string tableName, int id, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(entity);

        EntityMetadata metadata = EntityMetadataProvider.Get(entity.GetType(), _policy);
        SqlCommandSpec command = _builder.BuildUpdate(tableName, metadata, id, entity);
        return await _executor.ExecuteNonQueryAsync(command, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> DeleteAsync(string tableName, int id, CancellationToken cancellationToken = default)
    {
        SqlCommandSpec command = _builder.BuildDelete(tableName, id);
        return await _executor.ExecuteNonQueryAsync(command, cancellationToken).ConfigureAwait(false);
    }

    private static ISqlExecutor CreateExecutor(string connectionString, OrmOptions? options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        int timeout = (options ?? new OrmOptions()).CommandTimeoutSeconds;
        return new AdoNetSqlExecutor(new NpgsqlConnectionFactory(connectionString), timeout);
    }
}
