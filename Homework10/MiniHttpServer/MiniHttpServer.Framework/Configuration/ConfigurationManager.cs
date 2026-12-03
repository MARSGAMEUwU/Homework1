using System.Text.Json;

namespace MiniHttpServer.Framework.Configuration;

/// <summary>
/// Потокобезопасный Singleton, который один раз загружает settings.json
/// и предоставляет всем компонентам единый экземпляр <see cref="ServerSettings"/>.
/// </summary>
/// <remarks>
/// Файл читается при первом обращении к <see cref="Instance"/> и больше не перечитывается.
/// Для тестов и нестандартных сценариев доступны фабрики <see cref="FromJson"/> и <see cref="FromFile"/>,
/// которые создают независимые экземпляры, не затрагивая Singleton.
/// </remarks>
public sealed class ConfigurationManager
{
    /// <summary>Имя переменной окружения, позволяющей указать другой файл настроек.</summary>
    public const string SettingsPathVariable = "MINIHTTPSERVER_SETTINGS";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly Lazy<ConfigurationManager> LazyInstance =
        new(() => FromFile(ResolveSettingsPath()), LazyThreadSafetyMode.ExecutionAndPublication);

    private readonly JsonElement _root;

    private ConfigurationManager(JsonElement root, ServerSettings settings)
    {
        _root = root;
        Settings = settings;
    }

    /// <summary>Единственный экземпляр менеджера конфигурации приложения.</summary>
    public static ConfigurationManager Instance => LazyInstance.Value;

    /// <summary>Настройки сервера.</summary>
    public ServerSettings Settings { get; }

    /// <summary>Создаёт менеджер из JSON-текста.</summary>
    /// <exception cref="InvalidOperationException">JSON некорректен или настройки не проходят проверку.</exception>
    public static ConfigurationManager FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        try
        {
            using JsonDocument document = JsonDocument.Parse(json, DocumentOptions);
            JsonElement root = document.RootElement.Clone();

            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("Корневым элементом настроек должен быть JSON-объект.");
            }

            ServerSettings settings = root.Deserialize<ServerSettings>(SerializerOptions)
                ?? throw new InvalidOperationException("Не удалось прочитать настройки сервера.");

            settings.EnsureValid();
            return new ConfigurationManager(root, settings);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("Файл настроек содержит некорректный JSON: " + ex.Message, ex);
        }
    }

    /// <summary>Создаёт менеджер из файла настроек.</summary>
    public static ConfigurationManager FromFile(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Файл настроек не найден: " + path, path);
        }

        return FromJson(File.ReadAllText(path));
    }

    /// <summary>
    /// Читает произвольный раздел settings.json (например, "Smtp") как отдельную модель.
    /// Если раздела нет — возвращает объект со значениями по умолчанию.
    /// </summary>
    public T GetSection<T>(string name)
        where T : new()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (_root.TryGetProperty(name, out JsonElement section) && section.ValueKind == JsonValueKind.Object)
        {
            try
            {
                return section.Deserialize<T>(SerializerOptions) ?? new T();
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Раздел '{name}' файла настроек некорректен: {ex.Message}", ex);
            }
        }

        return new T();
    }

    private static string ResolveSettingsPath()
    {
        string? fromEnvironment = Environment.GetEnvironmentVariable(SettingsPathVariable);
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
        {
            return fromEnvironment;
        }

        string besideApplication = Path.Combine(AppContext.BaseDirectory, "settings.json");
        if (File.Exists(besideApplication))
        {
            return besideApplication;
        }

        return Path.Combine(Directory.GetCurrentDirectory(), "settings.json");
    }
}
