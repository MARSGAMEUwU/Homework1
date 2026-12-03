using MiniHttpServer.ORM;
using MiniHttpServer.ORM.Execution;
using MiniHttpServer.ORM.Mapping;
using MiniHttpServer.ORM.Sql;

namespace MiniHttpServer.Services;

/// <summary>
/// Исполнитель-заглушка для случая, когда строка подключения не задана: приложение стартует,
/// страницы без базы данных работают, а любое обращение к БД даёт понятную <see cref="OrmException"/> (ответ 500).
/// </summary>
public sealed class UnconfiguredSqlExecutor : ISqlExecutor
{
    private static OrmException Error() =>
        new("Строка подключения к базе данных не задана (ConnectionString или MINIHTTPSERVER_CONNECTION_STRING).");

    public Task<int> ExecuteNonQueryAsync(SqlCommandSpec command, CancellationToken cancellationToken = default) =>
        Task.FromException<int>(Error());

    public Task<IReadOnlyList<T>> QueryAsync<T>(SqlCommandSpec command, EntityMetadata metadata, CancellationToken cancellationToken = default)
        where T : class, new() =>
        Task.FromException<IReadOnlyList<T>>(Error());
}
