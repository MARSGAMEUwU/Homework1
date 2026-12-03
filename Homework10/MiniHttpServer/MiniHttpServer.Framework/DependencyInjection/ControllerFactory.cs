namespace MiniHttpServer.Framework.DependencyInjection;

/// <summary>
/// Создаёт экземпляр контроллера на каждый запрос: выбирает публичный конструктор
/// с наибольшим числом параметров, для которых нашлись сервисы.
/// </summary>
public sealed class ControllerFactory
{
    private readonly IServiceProvider _services;

    public ControllerFactory(IServiceProvider services)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
    }

    /// <exception cref="InvalidOperationException">Подходящий конструктор не найден.</exception>
    public object Create(Type controllerType)
    {
        ArgumentNullException.ThrowIfNull(controllerType);

        foreach (var constructor in controllerType.GetConstructors().OrderByDescending(c => c.GetParameters().Length))
        {
            var parameters = constructor.GetParameters();
            var arguments = new object?[parameters.Length];
            bool resolved = true;

            for (int i = 0; i < parameters.Length; i++)
            {
                object? service = parameters[i].ParameterType == typeof(IServiceProvider)
                    ? _services
                    : _services.GetService(parameters[i].ParameterType);

                if (service == null)
                {
                    if (parameters[i].HasDefaultValue)
                    {
                        service = parameters[i].DefaultValue;
                    }
                    else
                    {
                        resolved = false;
                        break;
                    }
                }

                arguments[i] = service;
            }

            if (resolved)
            {
                return constructor.Invoke(arguments);
            }
        }

        throw new InvalidOperationException(
            $"Не удалось создать контроллер {controllerType.Name}: не найден конструктор, " +
            "все параметры которого зарегистрированы в контейнере зависимостей.");
    }
}
