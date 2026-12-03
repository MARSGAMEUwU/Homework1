using MiniHttpServer.Framework.Configuration;

namespace MiniHttpServer.Services;

/// <summary>Выбор строки подключения к базе данных.</summary>
public static class DatabaseSettings
{
    /// <summary>Имя переменной окружения, которая переопределяет ConnectionString из settings.json.</summary>
    public const string ConnectionStringVariable = "MINIHTTPSERVER_CONNECTION_STRING";

    /// <summary>Строка из переменной окружения, если она задана, иначе из настроек (может быть пустой).</summary>
    public static string ResolveConnectionString(ServerSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        string? fromEnvironment = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        return string.IsNullOrWhiteSpace(fromEnvironment) ? settings.ConnectionString : fromEnvironment;
    }
}
