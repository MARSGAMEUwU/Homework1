using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Context;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.UnitTests.Fakes;

public enum Color
{
    Red,
    Green
}

/// <summary>Контроллер с набором действий для проверки маршрутизации и вызова.</summary>
[Controller]
public class SampleController : BaseController
{
    private readonly Guid _id = Guid.NewGuid();

    [Get]
    public IHttpResult Index() => Html("<h1>index</h1>");

    [Get]
    public IHttpResult Hello() => Text("hello");

    [Post]
    public IHttpResult Submit() => Text("submitted");

    [Get]
    [Post]
    public IHttpResult Both() => Text("both");

    [Get]
    public IHttpResult Add(int a, int b) => Text((a + b).ToString());

    [Get]
    public IHttpResult Greet(string name, string? title = null) => Text((title == null ? string.Empty : title + " ") + name);

    [Get]
    public IHttpResult Optional(int? page) => Text(page?.ToString() ?? "none");

    [Get]
    public IHttpResult WithDefault(int size = 10) => Text(size.ToString());

    [Get]
    public IHttpResult Paint(Color color) => Text(color.ToString());

    [Post]
    public IHttpResult Form(string name, int age) => Json(new { name, age });

    [Get]
    public IHttpResult Fail() => throw new InvalidOperationException("secret failure details");

    [Get]
    public IHttpResult ReturnsNull() => null!;

    [Get]
    public string WrongReturnType() => "oops";

    [Get]
    public async Task<IHttpResult> Async()
    {
        await Task.Yield();
        return Text("async");
    }

    [Get]
    public IHttpResult WhoAmI() => Text(Context.Request.Path);

    [Get]
    public IHttpResult Cancelable(CancellationToken token) => Text(token.CanBeCanceled.ToString());

    [Get]
    public IHttpResult Id() => Text(_id.ToString());

    // Нет атрибута [Get]/[Post] — по HTTP недоступен.
    public IHttpResult NotAnAction() => Text("hidden");
}

/// <summary>Класс без [Controller] — игнорируется.</summary>
public class PlainClass
{
    [Get]
    public IHttpResult Run() => new TextResult("plain");
}

[Controller]
public abstract class AbstractController
{
    [Get]
    public IHttpResult Run() => new TextResult("abstract");
}

/// <summary>Суффикс Controller убирается из имени маршрута.</summary>
[Controller]
public class UsersController
{
    [Get]
    public IHttpResult List() => new TextResult("users");
}

/// <summary>Без суффикса имя остаётся как есть.</summary>
[Controller]
public class Pages
{
    [Get]
    public IHttpResult Index() => new TextResult("pages");
}

/// <summary>Контроллер без BaseController тоже работает.</summary>
[Controller]
public class StandaloneController
{
    [Get]
    public IHttpResult Ping() => new TextResult("pong");
}

public interface IGreeter
{
    string Greet(string name);
}

public sealed class Greeter : IGreeter
{
    public string Greet(string name) => "Hello, " + name;
}

/// <summary>Контроллер, получающий сервис через конструктор.</summary>
[Controller]
public class GreetingController : BaseController
{
    private readonly IGreeter _greeter;

    public GreetingController(IGreeter greeter)
    {
        _greeter = greeter;
    }

    [Get]
    public IHttpResult Say(string name) => Text(_greeter.Greet(name));
}

/// <summary>Контроллер, который нужно освободить после запроса.</summary>
[Controller]
public class DisposableController : IDisposable
{
    public static int DisposeCount;

    [Get]
    public IHttpResult Run() => new TextResult("disposable");

    public void Dispose() => Interlocked.Increment(ref DisposeCount);
}

public static class ConflictA
{
    [Controller]
    public class ConflictController
    {
        [Get]
        public IHttpResult Run() => new TextResult("A");
    }
}

public static class ConflictB
{
    [Controller]
    public class ConflictController
    {
        [Get]
        public IHttpResult Run() => new TextResult("B");
    }
}

[Controller]
public class OverloadController
{
    [Get]
    public IHttpResult Run() => new TextResult("0");

    [Get]
    public IHttpResult Run(int x) => new TextResult("1");
}

/// <summary>Открывает защищённые методы BaseController для проверки.</summary>
public sealed class ProbeController : BaseController
{
    public IHttpContext CurrentContext => Context;

    public IServiceProvider CurrentServices => Services;

    public IHttpResult CallHtml(string html, int status = 200) => Html(html, status);

    public IHttpResult CallJson(object data, int status = 200) => Json(data, status);

    public IHttpResult CallText(string text, int status = 200) => Text(text, status);

    public IHttpResult CallRedirect(string location, bool permanent = false) => Redirect(location, permanent);

    public IHttpResult CallPage(string template, object model, int status = 200) => Page(template, model, status);
}
