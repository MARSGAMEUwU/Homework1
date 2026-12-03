namespace MiniHttpServer.Framework.DependencyInjection;

/// <summary>
/// Минимальный контейнер зависимостей. Нужен, чтобы контроллеры получали сервисы через конструктор
/// (например, IEmailService), а не создавали их сами — это упрощает тестирование и расширение.
/// Все регистрации выполняются при запуске приложения; разрешение зависимостей потокобезопасно.
/// </summary>
public sealed class ServiceContainer : IServiceProvider
{
    private readonly object _sync = new();
    private readonly Dictionary<Type, Func<IServiceProvider, object>> _factories = new();
    private readonly Dictionary<Type, object> _singletons = new();
    private readonly HashSet<Type> _singletonTypes = new();

    /// <summary>Регистрирует готовый экземпляр.</summary>
    public ServiceContainer AddSingleton<TService>(TService instance)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(instance);

        lock (_sync)
        {
            _singletons[typeof(TService)] = instance;
            _singletonTypes.Add(typeof(TService));
            _factories.Remove(typeof(TService));
        }

        return this;
    }

    /// <summary>Регистрирует сервис, который создаётся при первом обращении и затем переиспользуется.</summary>
    public ServiceContainer AddLazySingleton<TService>(Func<IServiceProvider, TService> factory)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(factory);

        lock (_sync)
        {
            _factories[typeof(TService)] = sp => factory(sp);
            _singletonTypes.Add(typeof(TService));
            _singletons.Remove(typeof(TService));
        }

        return this;
    }

    /// <summary>Регистрирует сервис, новый экземпляр которого создаётся при каждом обращении.</summary>
    public ServiceContainer AddTransient<TService>(Func<IServiceProvider, TService> factory)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(factory);

        lock (_sync)
        {
            _factories[typeof(TService)] = sp => factory(sp);
            _singletonTypes.Remove(typeof(TService));
            _singletons.Remove(typeof(TService));
        }

        return this;
    }

    /// <inheritdoc />
    public object? GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);

        if (serviceType == typeof(IServiceProvider) || serviceType == typeof(ServiceContainer))
        {
            return this;
        }

        Func<IServiceProvider, object>? factory;
        bool isSingleton;

        lock (_sync)
        {
            if (_singletons.TryGetValue(serviceType, out object? existing))
            {
                return existing;
            }

            if (!_factories.TryGetValue(serviceType, out factory))
            {
                return null;
            }

            isSingleton = _singletonTypes.Contains(serviceType);
        }

        // Фабрика вызывается вне блокировки: она может обращаться к контейнеру за другими сервисами.
        object created = factory(this);
        if (!isSingleton)
        {
            return created;
        }

        lock (_sync)
        {
            // Если другой поток успел создать экземпляр раньше — используем его.
            if (_singletons.TryGetValue(serviceType, out object? winner))
            {
                return winner;
            }

            _singletons[serviceType] = created;
            return created;
        }
    }
}
