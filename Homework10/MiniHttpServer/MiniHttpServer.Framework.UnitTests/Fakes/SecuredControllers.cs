using System.Reflection;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.UnitTests.Fakes;

/// <summary>Журнал вызовов действий: показывает, дошёл ли запрос до метода контроллера.</summary>
public sealed class CallLog
{
    public List<string> Calls { get; } = new();
}

/// <summary>Сеансы «на словаре» с возможностью объявить сеанс истёкшим.</summary>
public sealed class FakeUserSessionService : IUserSessionService
{
    private readonly Dictionary<string, int> _sessions = new();
    private int _counter;

    public string CreateSession(int userId)
    {
        string id = "session-" + ++_counter;
        _sessions[id] = userId;
        return id;
    }

    public int? GetUserId(string? sessionId) =>
        sessionId != null && _sessions.TryGetValue(sessionId, out int userId) ? userId : null;

    public void RemoveSession(string? sessionId)
    {
        if (sessionId != null)
        {
            _sessions.Remove(sessionId);
        }
    }

    /// <summary>Имитирует истечение срока: сеанс исчезает.</summary>
    public void Expire(string sessionId) => _sessions.Remove(sessionId);
}

/// <summary>Контроллер с открытым и защищёнными действиями.</summary>
[Controller]
public class MixedController : BaseController
{
    private readonly CallLog _log;

    public MixedController(CallLog log) => _log = log;

    [Get]
    public IHttpResult Open()
    {
        _log.Calls.Add("Open");
        return Text("open");
    }

    [Get]
    [Authorize]
    public IHttpResult Secret()
    {
        _log.Calls.Add("Secret");
        return Text("secret");
    }

    [Post]
    [Authorize]
    public IHttpResult SecretForm(int number)
    {
        _log.Calls.Add("SecretForm");
        return Text("number " + number);
    }

    [Get]
    [Authorize]
    public IHttpResult WhoAmI() => Text("user " + CurrentUserId);
}

/// <summary>Атрибут на классе защищает все действия.</summary>
[Controller]
[Authorize]
public class ClosedController : BaseController
{
    private readonly CallLog _log;

    public ClosedController(CallLog log) => _log = log;

    [Get]
    public IHttpResult Index()
    {
        _log.Calls.Add("Closed.Index");
        return Text("closed");
    }
}

/// <summary>Наследник защищённого класса (для проверки наследования атрибута).</summary>
public class ClosedDescendant : ClosedController
{
    public ClosedDescendant(CallLog log)
        : base(log)
    {
    }
}

public static class SecuredReflection
{
    public static MethodInfo Method(Type type, string name) =>
        type.GetMethod(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
        ?? type.GetMethod(name)!;
}
