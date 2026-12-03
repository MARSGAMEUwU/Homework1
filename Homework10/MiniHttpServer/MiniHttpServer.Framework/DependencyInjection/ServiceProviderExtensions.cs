namespace MiniHttpServer.Framework.DependencyInjection;

/// <summary>Типизированное получение сервисов из любого <see cref="IServiceProvider"/>.</summary>
public static class ServiceProviderExtensions
{
    /// <summary>Возвращает сервис или null, если он не зарегистрирован.</summary>
    public static TService? GetService<TService>(this IServiceProvider provider)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(provider);
        return provider.GetService(typeof(TService)) as TService;
    }

    /// <summary>Возвращает сервис или выбрасывает исключение, если он не зарегистрирован.</summary>
    public static TService GetRequiredService<TService>(this IServiceProvider provider)
        where TService : class
    {
        return provider.GetService<TService>()
            ?? throw new InvalidOperationException($"Сервис {typeof(TService).Name} не зарегистрирован.");
    }
}
