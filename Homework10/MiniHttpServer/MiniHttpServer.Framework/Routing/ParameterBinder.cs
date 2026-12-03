namespace MiniHttpServer.Framework.Routing;

/// <summary>Результат привязки параметров.</summary>
public sealed class BindingResult
{
    private BindingResult(bool success, object?[] arguments, string? error)
    {
        Success = success;
        Arguments = arguments;
        Error = error;
    }

    public bool Success { get; }

    /// <summary>Аргументы для вызова метода (при успехе).</summary>
    public object?[] Arguments { get; }

    /// <summary>Понятное описание проблемы (при ошибке) — подходит для ответа 400.</summary>
    public string? Error { get; }

    public static BindingResult Ok(object?[] arguments) => new(true, arguments, null);

    public static BindingResult Fail(string error) => new(false, Array.Empty<object?>(), error);
}

/// <summary>
/// Привязка параметров (Model Binding): сопоставляет значения запроса с параметрами метода по именам
/// и преобразует строки в нужные типы.
/// </summary>
public static class ParameterBinder
{
    public static BindingResult Bind(
        RouteDescriptor route,
        IReadOnlyDictionary<string, string> values,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(values);

        var arguments = new object?[route.Parameters.Count];

        for (int i = 0; i < route.Parameters.Count; i++)
        {
            ActionParameter parameter = route.Parameters[i];

            if (parameter.IsCancellationToken)
            {
                arguments[i] = cancellationToken;
                continue;
            }

            bool present = values.TryGetValue(parameter.Name, out string? raw) && raw != null;

            // Пустое поле формы для нестроковых типов равносильно отсутствию значения.
            if (present && raw!.Length == 0 && parameter.Type != typeof(string))
            {
                present = false;
            }

            if (!present)
            {
                if (parameter.HasDefaultValue)
                {
                    arguments[i] = parameter.DefaultValue;
                }
                else if (parameter.IsOptional)
                {
                    arguments[i] = null;
                }
                else
                {
                    return BindingResult.Fail($"Отсутствует обязательный параметр '{parameter.Name}'.");
                }

                continue;
            }

            if (!ValueConverter.TryConvert(raw!, parameter.Type, out object? converted))
            {
                Type displayType = Nullable.GetUnderlyingType(parameter.Type) ?? parameter.Type;
                return BindingResult.Fail(
                    $"Параметр '{parameter.Name}' имеет неверный формат (ожидается {displayType.Name}).");
            }

            arguments[i] = converted;
        }

        return BindingResult.Ok(arguments);
    }
}
