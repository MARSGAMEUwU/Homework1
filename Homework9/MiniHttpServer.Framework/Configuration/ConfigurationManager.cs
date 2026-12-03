using System.Text.Json;

namespace MiniHttpServer.Framework.Configuration;

public sealed class ConfigurationManager
{
    public static ConfigurationManager Instance { get; } = new();
    public ServerSettings Settings { get; }

    private ConfigurationManager()
    {
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "settings.json"));
        Settings = JsonSerializer.Deserialize<ServerSettings>(json)
            ?? throw new InvalidOperationException("Не удалось прочитать настройки сервера.");
    }
}
