using System.Net.Mail;
using MiniHttpServer.Framework.Logging;
using MiniHttpServer.Services;

namespace MiniHttpServer.UnitTests.Fakes;

public sealed class ListLogger : IServerLogger
{
    public List<string> Errors { get; } = new();

    public void Info(string message)
    {
    }

    public void Warning(string message)
    {
    }

    public void Error(string message, Exception? exception = null) => Errors.Add(message);
}

public sealed class FakeEmailService : IEmailService
{
    public List<EmailMessage> Sent { get; } = new();

    public Exception? ToThrow { get; set; }

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (ToThrow != null)
        {
            throw ToThrow;
        }

        Sent.Add(message);
        return Task.CompletedTask;
    }
}

public sealed class RecordingTransport : IMailTransport
{
    public List<(string From, string To, string Subject, string Body)> Messages { get; } = new();

    public Exception? ToThrow { get; set; }

    public Task SendAsync(MailMessage message, CancellationToken cancellationToken = default)
    {
        if (ToThrow != null)
        {
            throw ToThrow;
        }

        Messages.Add((message.From!.Address, message.To[0].Address, message.Subject, message.Body));
        return Task.CompletedTask;
    }
}

/// <summary>ORM в памяти: таблицы хранятся в словарях, Id выдаётся как в базе данных (по возрастанию).</summary>
public sealed class FakeOrmContext : MiniHttpServer.ORM.IOrmContext
{
    private readonly object _sync = new();
    private readonly Dictionary<string, List<object>> _tables = new(StringComparer.OrdinalIgnoreCase);
    private int _nextId = 1;

    public Exception? ToThrow { get; set; }

    public List<string> Calls { get; } = new();

    public CancellationToken LastToken { get; private set; }

    private static System.Reflection.PropertyInfo IdProperty(Type type) =>
        type.GetProperty("Id") ?? throw new InvalidOperationException("Нет свойства Id.");

    private List<object> Table(string name)
    {
        if (!_tables.TryGetValue(name, out List<object>? rows))
        {
            rows = new List<object>();
            _tables[name] = rows;
        }

        return rows;
    }

    private void Enter(string call, CancellationToken token)
    {
        Calls.Add(call);
        LastToken = token;
        if (ToThrow != null)
        {
            throw ToThrow;
        }
    }

    public Task<IReadOnlyList<T>> GetAllAsync<T>(string tableName, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        lock (_sync)
        {
            Enter("GetAll:" + tableName, cancellationToken);
            return Task.FromResult<IReadOnlyList<T>>(Table(tableName).Cast<T>().ToList());
        }
    }

    public Task<T?> GetByIdAsync<T>(string tableName, int id, CancellationToken cancellationToken = default)
        where T : class, new()
    {
        lock (_sync)
        {
            Enter("GetById:" + tableName, cancellationToken);
            T? found = Table(tableName).Cast<T>().FirstOrDefault(row => (int)IdProperty(typeof(T)).GetValue(row)! == id);
            return Task.FromResult(found);
        }
    }

    public Task<int> InsertAsync<T>(string tableName, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        lock (_sync)
        {
            Enter("Insert:" + tableName, cancellationToken);
            IdProperty(entity.GetType()).SetValue(entity, _nextId++);
            Table(tableName).Add(entity);
            return Task.FromResult(1);
        }
    }

    public Task<int> UpdateAsync<T>(string tableName, int id, T entity, CancellationToken cancellationToken = default)
        where T : class
    {
        lock (_sync)
        {
            Enter("Update:" + tableName, cancellationToken);
            List<object> rows = Table(tableName);
            int index = rows.FindIndex(row => (int)IdProperty(row.GetType()).GetValue(row)! == id);
            if (index < 0)
            {
                return Task.FromResult(0);
            }

            IdProperty(entity.GetType()).SetValue(entity, id);
            rows[index] = entity;
            return Task.FromResult(1);
        }
    }

    public Task<int> DeleteAsync(string tableName, int id, CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            Enter("Delete:" + tableName, cancellationToken);
            int removed = Table(tableName).RemoveAll(row => (int)IdProperty(row.GetType()).GetValue(row)! == id);
            return Task.FromResult(removed);
        }
    }
}
