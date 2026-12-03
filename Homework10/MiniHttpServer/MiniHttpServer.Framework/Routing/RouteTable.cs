using System.Reflection;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Routing;

/// <summary>Результат поиска маршрута.</summary>
public enum RouteMatchKind
{
    /// <summary>Подходящего контроллера или метода нет.</summary>
    NotFound,

    /// <summary>Маршрут найден.</summary>
    Found,

    /// <summary>Адрес существует, но не для этого HTTP-метода.</summary>
    MethodNotAllowed
}

/// <summary>Результат <see cref="RouteTable.Match"/>.</summary>
public sealed class RouteMatch
{
    private RouteMatch(RouteMatchKind kind, RouteDescriptor? route, IReadOnlyCollection<string> allowedMethods)
    {
        Kind = kind;
        Route = route;
        AllowedMethods = allowedMethods;
    }

    public RouteMatchKind Kind { get; }

    public RouteDescriptor? Route { get; }

    /// <summary>HTTP-методы, разрешённые для адреса (заполняется при MethodNotAllowed).</summary>
    public IReadOnlyCollection<string> AllowedMethods { get; }

    public static RouteMatch NotFound { get; } = new(RouteMatchKind.NotFound, null, Array.Empty<string>());

    public static RouteMatch Found(RouteDescriptor route) => new(RouteMatchKind.Found, route, Array.Empty<string>());

    public static RouteMatch MethodNotAllowed(IReadOnlyCollection<string> allowed) =>
        new(RouteMatchKind.MethodNotAllowed, null, allowed);
}

/// <summary>
/// Таблица маршрутов. Строится один раз при запуске через Reflection:
/// ищет классы с [Controller] и их методы с [Get]/[Post]; после этого поиск маршрута — обычный поиск в словаре.
/// </summary>
public sealed class RouteTable
{
    private const string ControllerSuffix = "Controller";
    private const string DefaultAction = "index";

    private readonly Dictionary<string, Dictionary<string, RouteDescriptor>> _routes;

    private RouteTable(Dictionary<string, Dictionary<string, RouteDescriptor>> routes)
    {
        _routes = routes;
        Routes = routes.Values.SelectMany(byMethod => byMethod.Values).ToList();
    }

    /// <summary>Все зарегистрированные маршруты.</summary>
    public IReadOnlyList<RouteDescriptor> Routes { get; }

    /// <summary>Строит таблицу по всем типам указанных сборок.</summary>
    public static RouteTable FromAssemblies(params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        return FromTypes(assemblies.SelectMany(GetLoadableTypes));
    }

    /// <summary>Строит таблицу по перечисленным типам (классы без [Controller] игнорируются).</summary>
    /// <exception cref="InvalidOperationException">Два метода претендуют на один и тот же маршрут.</exception>
    public static RouteTable FromTypes(IEnumerable<Type> types)
    {
        ArgumentNullException.ThrowIfNull(types);

        var routes = new Dictionary<string, Dictionary<string, RouteDescriptor>>(StringComparer.OrdinalIgnoreCase);
        var nullability = new NullabilityInfoContext();

        foreach (Type type in types)
        {
            if (!type.IsClass || type.IsAbstract || type.IsGenericTypeDefinition
                || type.GetCustomAttribute<ControllerAttribute>(inherit: true) == null)
            {
                continue;
            }

            string controllerName = GetControllerName(type);

            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (method.IsGenericMethodDefinition || method.IsSpecialName || method.DeclaringType == typeof(object))
                {
                    continue;
                }

                foreach (HttpMethodAttribute attribute in method.GetCustomAttributes<HttpMethodAttribute>(inherit: true))
                {
                    string httpMethod = attribute.HttpMethod.ToUpperInvariant();
                    string key = controllerName + "/" + method.Name;

                    if (!routes.TryGetValue(key, out Dictionary<string, RouteDescriptor>? byMethod))
                    {
                        byMethod = new Dictionary<string, RouteDescriptor>(StringComparer.OrdinalIgnoreCase);
                        routes[key] = byMethod;
                    }

                    var descriptor = new RouteDescriptor(
                        controllerName,
                        method.Name,
                        httpMethod,
                        type,
                        method,
                        BuildParameters(method, nullability),
                        GetReturnKind(method));

                    if (!byMethod.TryAdd(httpMethod, descriptor))
                    {
                        throw new InvalidOperationException(
                            $"Конфликт маршрутов: {descriptor} уже занят методом {byMethod[httpMethod]}. " +
                            "Переименуйте метод или уберите перегрузку.");
                    }
                }
            }
        }

        return new RouteTable(routes);
    }

    /// <summary>
    /// Ищет маршрут для пути вида /{controller}/{method}; путь /{controller} вызывает действие Index.
    /// </summary>
    public RouteMatch Match(string httpMethod, string path)
    {
        ArgumentNullException.ThrowIfNull(httpMethod);
        ArgumentNullException.ThrowIfNull(path);

        string[] segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Length > 2)
        {
            return RouteMatch.NotFound;
        }

        string key = segments[0] + "/" + (segments.Length == 2 ? segments[1] : DefaultAction);
        if (!_routes.TryGetValue(key, out Dictionary<string, RouteDescriptor>? byMethod))
        {
            return RouteMatch.NotFound;
        }

        if (byMethod.TryGetValue(httpMethod, out RouteDescriptor? route))
        {
            return RouteMatch.Found(route);
        }

        return RouteMatch.MethodNotAllowed(byMethod.Keys.OrderBy(m => m, StringComparer.Ordinal).ToList());
    }

    private static string GetControllerName(Type type)
    {
        string name = type.Name;
        return name.Length > ControllerSuffix.Length && name.EndsWith(ControllerSuffix, StringComparison.OrdinalIgnoreCase)
            ? name.Substring(0, name.Length - ControllerSuffix.Length)
            : name;
    }

    private static ActionReturnKind GetReturnKind(MethodInfo method)
    {
        Type returnType = method.ReturnType;

        if (typeof(IHttpResult).IsAssignableFrom(returnType))
        {
            return ActionReturnKind.Result;
        }

        if (returnType.IsGenericType
            && returnType.GetGenericTypeDefinition() == typeof(Task<>)
            && typeof(IHttpResult).IsAssignableFrom(returnType.GetGenericArguments()[0]))
        {
            return ActionReturnKind.AsyncResult;
        }

        return ActionReturnKind.Invalid;
    }

    private static List<ActionParameter> BuildParameters(MethodInfo method, NullabilityInfoContext nullability)
    {
        var result = new List<ActionParameter>();

        foreach (ParameterInfo parameter in method.GetParameters())
        {
            bool optional = Nullable.GetUnderlyingType(parameter.ParameterType) != null
                || (!parameter.ParameterType.IsValueType
                    && nullability.Create(parameter).WriteState == NullabilityState.Nullable);

            result.Add(new ActionParameter(
                parameter.Name ?? string.Empty,
                parameter.ParameterType,
                optional,
                parameter.HasDefaultValue,
                parameter.HasDefaultValue ? parameter.DefaultValue : null));
        }

        return result;
    }

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t != null).Select(t => t!);
        }
    }
}
