using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer.UnitTests.Authentication;

/// <summary>Часы, которыми управляет тест: срок действия сеанса проверяется без ожидания.</summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 11, 20, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan delta) => _now = _now.Add(delta);
}

[TestClass]
public class UserSessionServiceTests
{
    private ManualTimeProvider _time = null!;
    private UserSessionService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        _time = new ManualTimeProvider();
        _service = new UserSessionService(timeProvider: _time);
    }

    // ---------- Создание ----------

    [TestMethod]
    public void CreateSession_ReturnsNonEmptyId()
    {
        string id = _service.CreateSession(1);

        Assert.IsFalse(string.IsNullOrWhiteSpace(id));
    }

    [TestMethod]
    public void CreateSession_IdIs256BitHex()
    {
        string id = _service.CreateSession(1);

        Assert.AreEqual(64, id.Length);
        Assert.IsTrue(id.All(Uri.IsHexDigit));
    }

    [TestMethod]
    public void CreateSession_ManyCalls_GiveUniqueIds()
    {
        var ids = Enumerable.Range(0, 1000).Select(_ => _service.CreateSession(1)).ToList();

        Assert.AreEqual(1000, ids.Distinct().Count());
    }

    [TestMethod]
    public void CreateSession_SameUserTwice_GivesTwoIndependentSessions()
    {
        string first = _service.CreateSession(5);
        string second = _service.CreateSession(5);

        _service.RemoveSession(first);

        Assert.IsNull(_service.GetUserId(first));
        Assert.AreEqual(5, _service.GetUserId(second));
    }

    [TestMethod]
    public async Task CreateSession_ParallelCalls_AllIdsUnique()
    {
        var tasks = Enumerable.Range(0, 200).Select(i => Task.Run(() => _service.CreateSession(i)));

        string[] ids = await Task.WhenAll(tasks);

        Assert.AreEqual(200, ids.Distinct().Count());
        Assert.AreEqual(200, _service.Count);
    }

    // ---------- Получение пользователя ----------

    [TestMethod]
    public void GetUserId_ActiveSession_ReturnsUser()
    {
        string id = _service.CreateSession(42);

        Assert.AreEqual(42, _service.GetUserId(id));
    }

    [DataTestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    public void GetUserId_MissingId_ReturnsNull(string? sessionId)
    {
        _service.CreateSession(1);

        Assert.IsNull(_service.GetUserId(sessionId));
    }

    [TestMethod]
    public void GetUserId_UnknownId_ReturnsNull()
    {
        _service.CreateSession(1);

        Assert.IsNull(_service.GetUserId("unknown"));
    }

    [TestMethod]
    public void GetUserId_IdIsCaseSensitive()
    {
        string id = _service.CreateSession(1);

        Assert.IsNull(_service.GetUserId(id.ToUpperInvariant()));
    }

    // ---------- Срок действия ----------

    [TestMethod]
    public void GetUserId_JustBeforeExpiry_StillValid()
    {
        string id = _service.CreateSession(1);

        _time.Advance(UserSessionService.DefaultLifetime - TimeSpan.FromSeconds(1));

        Assert.AreEqual(1, _service.GetUserId(id));
    }

    [TestMethod]
    public void GetUserId_AtExpiry_ReturnsNull()
    {
        string id = _service.CreateSession(1);

        _time.Advance(UserSessionService.DefaultLifetime);

        Assert.IsNull(_service.GetUserId(id));
    }

    [TestMethod]
    public void GetUserId_ExpiredSession_IsRemovedFromStorage()
    {
        string id = _service.CreateSession(1);
        _time.Advance(TimeSpan.FromHours(1));

        _service.GetUserId(id);

        Assert.AreEqual(0, _service.Count);
    }

    [TestMethod]
    public void CustomLifetime_IsRespected()
    {
        var service = new UserSessionService(TimeSpan.FromSeconds(10), _time);
        string id = service.CreateSession(1);

        _time.Advance(TimeSpan.FromSeconds(11));

        Assert.IsNull(service.GetUserId(id));
    }

    [DataTestMethod]
    [DataRow(0)]
    [DataRow(-5)]
    public void Constructor_NonPositiveLifetime_Throws(int seconds)
    {
        AssertEx.Throws<ArgumentOutOfRangeException>(() => new UserSessionService(TimeSpan.FromSeconds(seconds)));
    }

    [TestMethod]
    public void PurgeExpired_RemovesOnlyExpiredSessions()
    {
        string old = _service.CreateSession(1);
        _time.Advance(TimeSpan.FromMinutes(20));
        string fresh = _service.CreateSession(2);
        _time.Advance(TimeSpan.FromMinutes(15));

        int removed = _service.PurgeExpired();

        Assert.AreEqual(1, removed);
        Assert.IsNull(_service.GetUserId(old));
        Assert.AreEqual(2, _service.GetUserId(fresh));
    }

    [TestMethod]
    public void CreateSession_WhenStorageIsLarge_PurgesExpiredOnes()
    {
        for (int i = 0; i < 1000; i++)
        {
            _service.CreateSession(i);
        }

        _time.Advance(TimeSpan.FromHours(1));
        _service.CreateSession(-1);

        Assert.AreEqual(1, _service.Count);
    }

    // ---------- Удаление ----------

    [TestMethod]
    public void RemoveSession_MakesSessionInvalid()
    {
        string id = _service.CreateSession(1);

        _service.RemoveSession(id);

        Assert.IsNull(_service.GetUserId(id));
    }

    [DataTestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("nope")]
    public void RemoveSession_NullEmptyOrUnknown_DoesNotThrow(string? sessionId)
    {
        _service.RemoveSession(sessionId);
    }

    [TestMethod]
    public void RemoveSession_Twice_IsSafe()
    {
        string id = _service.CreateSession(1);

        _service.RemoveSession(id);
        _service.RemoveSession(id);

        Assert.AreEqual(0, _service.Count);
    }
}
