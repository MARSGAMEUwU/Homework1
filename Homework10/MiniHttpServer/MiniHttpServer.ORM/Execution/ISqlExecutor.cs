using MiniHttpServer.ORM.Mapping;
using MiniHttpServer.ORM.Sql;

namespace MiniHttpServer.ORM.Execution;

/// <summary>
/// Выполняет готовые SQL-команды. Граница между логикой ORM и базой данных:
/// в тестах подставляется поддельная реализация, в приложении — <see cref="AdoNetSqlExecutor"/>.
/// </summary>
public interface ISqlExecutor
{
    /// <summary>Выполняет INSERT/UPDATE/DELETE и возвращает число затронутых строк.</summary>
    Task<int> ExecuteNonQueryAsync(SqlCommandSpec command, CancellationToken cancellationToken = default);

    /// <summary>Выполняет SELECT и преобразует строки результата в объекты.</summary>
    Task<IReadOnlyList<T>> QueryAsync<T>(
        SqlCommandSpec command,
        EntityMetadata metadata,
        CancellationToken cancellationToken = default)
        where T : class, new();
}
