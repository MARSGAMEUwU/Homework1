using System.Collections.Concurrent;
using System.Security.Cryptography;
using MiniHttpServer.Framework.Authentication;

namespace MiniHttpServer.Services.Authentication;

/// <summary>
/// Пользовательские сеансы в оперативной памяти. Идентификатор сеанса — 256 случайных бит
/// от криптографического генератора (угадать нельзя), хранится в <see cref="ConcurrentDictionary{TKey,TValue}"/>.
/// После перезапуска сервера все сеансы теряются — для учебного проекта это допустимо.
/// Время берётся из <see cref="TimeProvider"/>, поэтому срок действия проверяется тестами без ожидания.
/// </summary>
public sealed class UserSessionService : IUserSessionService
{
    /// <summary>Срок жизни сеанса по умолчанию.</summary>
    public static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(30);

    // Когда в словаре накопится столько записей, при создании сеанса удаляются истёкшие (чтобы память не росла).
    private const int SweepThreshold = 1000;

    private readonly ConcurrentDictionary<string, SessionInfo> _sessions = new(StringComparer.Ordinal);
    private readonly TimeSpan _lifetime;
    private readonly TimeProvider _time;

    public UserSessionService(TimeSpan? lifetime = null, TimeProvider? timeProvider = null)
    {
        _lifetime = lifetime ?? DefaultLifetime;
        if (_lifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime), "Срок жизни сеанса должен быть положительным.");
        }

        _time = timeProvider ?? TimeProvider.System;
    }

    /// <summary>Число хранимых записей (вместе с истёкшими, которые ещё не удалены).</summary>
    public int Count => _sessions.Count;

    /// <inheritdoc />
    public string CreateSession(int userId)
    {
        if (_sessions.Count >= SweepThreshold)
        {
            PurgeExpired();
        }

        var session = new SessionInfo(userId, _time.GetUtcNow().Add(_lifetime));

        // Коллизия 256-битных значений практически невозможна; цикл защищает от неё без исключения для пользователя.
        for (int attempt = 0; attempt < 3; attempt++)
        {
            string sessionId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            if (_sessions.TryAdd(sessionId, session))
            {
                return sessionId;
            }
        }

        throw new InvalidOperationException("Не удалось создать уникальный сеанс.");
    }

    /// <inheritdoc />
    public int? GetUserId(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return null;
        }

        if (!_sessions.TryGetValue(sessionId, out SessionInfo? session))
        {
            return null;
        }

        if (session.ExpiresAt <= _time.GetUtcNow())
        {
            _sessions.TryRemove(sessionId, out _);
            return null;
        }

        return session.UserId;
    }

    /// <inheritdoc />
    public void RemoveSession(string? sessionId)
    {
        if (string.IsNullOrWhiteSpace(sessionId))
        {
            return;
        }

        _sessions.TryRemove(sessionId, out _);
    }

    /// <summary>Удаляет все истёкшие сеансы и возвращает их число.</summary>
    public int PurgeExpired()
    {
        DateTimeOffset now = _time.GetUtcNow();
        int removed = 0;

        foreach (KeyValuePair<string, SessionInfo> pair in _sessions)
        {
            if (pair.Value.ExpiresAt <= now && _sessions.TryRemove(pair))
            {
                removed++;
            }
        }

        return removed;
    }

    private sealed record SessionInfo(int UserId, DateTimeOffset ExpiresAt);
}
