using System.Data;
using MiniHttpServer.ORM.Execution;
using MiniHttpServer.ORM.Mapping;
using MiniHttpServer.ORM.Sql;

namespace MiniHttpServer.ORM.UnitTests.Fakes;

/// <summary>Поддельный исполнитель: запоминает команды и отвечает заранее заданными данными (без базы данных).</summary>
public sealed class FakeSqlExecutor : ISqlExecutor
{
    private readonly object _sync = new();
    private readonly List<SqlCommandSpec> _commands = new();
    private readonly List<CancellationToken> _tokens = new();

    public IReadOnlyList<SqlCommandSpec> Commands
    {
        get
        {
            lock (_sync)
            {
                return _commands.ToArray();
            }
        }
    }

    public IReadOnlyList<CancellationToken> Tokens
    {
        get
        {
            lock (_sync)
            {
                return _tokens.ToArray();
            }
        }
    }

    /// <summary>Результат INSERT/UPDATE/DELETE.</summary>
    public int AffectedRows { get; set; } = 1;

    /// <summary>Результат SELECT (по умолчанию — пустой).</summary>
    public DataTable? Result { get; set; }

    /// <summary>Исключение, которое выбрасывается вместо ответа.</summary>
    public Exception? ToThrow { get; set; }

    public Task<int> ExecuteNonQueryAsync(SqlCommandSpec command, CancellationToken cancellationToken = default)
    {
        Record(command, cancellationToken);
        return ToThrow != null ? Task.FromException<int>(ToThrow) : Task.FromResult(AffectedRows);
    }

    public Task<IReadOnlyList<T>> QueryAsync<T>(SqlCommandSpec command, EntityMetadata metadata, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        Record(command, cancellationToken);

        if (ToThrow != null)
        {
            return Task.FromException<IReadOnlyList<T>>(ToThrow);
        }

        DataTable table = Result ?? new DataTable();
        using DataTableReader reader = table.CreateDataReader();
        var entityReader = new EntityReader<T>(metadata, reader);
        return Task.FromResult<IReadOnlyList<T>>(entityReader.ReadAll(reader));
    }

    private void Record(SqlCommandSpec command, CancellationToken token)
    {
        lock (_sync)
        {
            _commands.Add(command);
            _tokens.Add(token);
        }
    }
}

/// <summary>Быстрое создание таблиц-результатов для <see cref="FakeSqlExecutor"/>.</summary>
public static class Tables
{
    public static DataTable Users(params object[][] rows)
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Email", typeof(string));
        table.Columns.Add("Age", typeof(int));

        foreach (object[] row in rows)
        {
            table.Rows.Add(row);
        }

        return table;
    }

    public static DataTable Products(params object[][] rows)
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(int));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Price", typeof(decimal));

        foreach (object[] row in rows)
        {
            table.Rows.Add(row);
        }

        return table;
    }
}
