using System.Reflection;

namespace MiniHttpServer.Framework.Routing;

/// <summary>Как возвращает результат метод контроллера.</summary>
public enum ActionReturnKind
{
    /// <summary>Метод возвращает IHttpResult.</summary>
    Result,

    /// <summary>Метод возвращает Task&lt;IHttpResult&gt; (или Task&lt;производный тип&gt;).</summary>
    AsyncResult,

    /// <summary>Возвращаемый тип не соответствует контракту; вызов даст ответ 500.</summary>
    Invalid
}

/// <summary>Описание параметра метода контроллера.</summary>
public sealed class ActionParameter
{
    public ActionParameter(string name, Type type, bool isOptional, bool hasDefaultValue, object? defaultValue)
    {
        Name = name;
        Type = type;
        IsOptional = isOptional;
        HasDefaultValue = hasDefaultValue;
        DefaultValue = defaultValue;
    }

    public string Name { get; }

    public Type Type { get; }

    /// <summary>Параметр можно не передавать: тип допускает null (int?, string?).</summary>
    public bool IsOptional { get; }

    public bool HasDefaultValue { get; }

    public object? DefaultValue { get; }

    /// <summary>Параметр CancellationToken заполняется фреймворком, а не берётся из запроса.</summary>
    public bool IsCancellationToken => Type == typeof(CancellationToken);
}

/// <summary>Один маршрут: HTTP-метод + /{controller}/{action} → метод класса.</summary>
public sealed class RouteDescriptor
{
    public RouteDescriptor(
        string controllerName,
        string actionName,
        string httpMethod,
        Type controllerType,
        MethodInfo method,
        IReadOnlyList<ActionParameter> parameters,
        ActionReturnKind returnKind)
    {
        ControllerName = controllerName;
        ActionName = actionName;
        HttpMethod = httpMethod;
        ControllerType = controllerType;
        Method = method;
        Parameters = parameters;
        ReturnKind = returnKind;
    }

    public string ControllerName { get; }

    public string ActionName { get; }

    public string HttpMethod { get; }

    public Type ControllerType { get; }

    public MethodInfo Method { get; }

    public IReadOnlyList<ActionParameter> Parameters { get; }

    public ActionReturnKind ReturnKind { get; }

    public override string ToString() => $"{HttpMethod} /{ControllerName}/{ActionName} -> {ControllerType.Name}.{Method.Name}";
}
