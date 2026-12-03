using System.Text.Json.Serialization;

namespace MiniHttpServer.Framework.Configuration;

/// <summary>
/// Модель настроек сервера (раздел верхнего уровня файла settings.json).
/// Обычный класс со свойствами, поэтому десериализуется System.Text.Json без обходных путей;
/// единый доступ к экземпляру обеспечивает <see cref="ConfigurationManager"/>.
/// </summary>
public sealed class ServerSettings
{
    /// <summary>Адрес, на котором слушает сервер (127.0.0.1, localhost, *).</summary>
    public string Host { get; set; } = "127.0.0.1";

    /// <summary>TCP-порт.</summary>
    public int Port { get; set; } = 8888;

    /// <summary>Необязательный префикс URL, например "connection". Пустая строка — корень сайта.</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>Каталог со статическими сайтами (относительно папки приложения).</summary>
    public string PublicDirectoryPath { get; set; } = "static";

    /// <summary>Каталог с HTML-шаблонами (относительно папки приложения).</summary>
    public string TemplatesDirectoryPath { get; set; } = "Templates";

    /// <summary>Имя файла, который отдаётся при запросе каталога.</summary>
    public string DefaultDocument { get; set; } = "index.html";

    /// <summary>Значение заголовка Server.</summary>
    public string ServerName { get; set; } = "MiniHttpServer/1.0";

    /// <summary>Максимум одновременно обрабатываемых запросов (защита от перегрузки).</summary>
    public int MaxConcurrentRequests { get; set; } = 128;

    /// <summary>Максимальный размер тела запроса в байтах.</summary>
    public long MaxRequestBodyBytes { get; set; } = 1_048_576;

    /// <summary>Сколько секунд ждать завершения запросов при остановке сервера.</summary>
    public int ShutdownTimeoutSeconds { get; set; } = 5;

    /// <summary>
    /// Строка подключения к базе данных (PostgreSQL). Пароль в файле хранить нельзя:
    /// его задают переменной окружения PGPASSWORD либо переопределяют всю строку переменной
    /// MINIHTTPSERVER_CONNECTION_STRING.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>Префикс прослушивания HttpListener, например http://127.0.0.1:8888/connection/.</summary>
    [JsonIgnore]
    public string Prefix
    {
        get
        {
            string path = Path.Trim('/');
            return path.Length == 0
                ? $"http://{Host}:{Port}/"
                : $"http://{Host}:{Port}/{path}/";
        }
    }

    /// <summary>Базовый путь URL без завершающего слэша: "" или "/connection".</summary>
    [JsonIgnore]
    public string BasePath
    {
        get
        {
            string path = Path.Trim('/');
            return path.Length == 0 ? string.Empty : "/" + path;
        }
    }

    /// <summary>Возвращает список ошибок конфигурации; пустой список — настройки корректны.</summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(Host) || Host.Any(char.IsWhiteSpace) || Host.Contains('/'))
        {
            errors.Add("Host: укажите адрес без пробелов и символа '/', например 127.0.0.1.");
        }

        if (Port < 1 || Port > 65535)
        {
            errors.Add("Port: допустимы значения от 1 до 65535.");
        }

        if (Path.IndexOfAny(new[] { '?', '#', ' ', '\\' }) >= 0)
        {
            errors.Add("Path: недопустимые символы (?, #, пробел, \\).");
        }

        if (string.IsNullOrWhiteSpace(PublicDirectoryPath))
        {
            errors.Add("PublicDirectoryPath: путь к каталогу статических файлов не задан.");
        }

        if (string.IsNullOrWhiteSpace(TemplatesDirectoryPath))
        {
            errors.Add("TemplatesDirectoryPath: путь к каталогу шаблонов не задан.");
        }

        if (string.IsNullOrWhiteSpace(DefaultDocument) || DefaultDocument.IndexOfAny(new[] { '/', '\\' }) >= 0)
        {
            errors.Add("DefaultDocument: укажите имя файла без каталогов, например index.html.");
        }

        if (MaxConcurrentRequests < 1)
        {
            errors.Add("MaxConcurrentRequests: значение должно быть не меньше 1.");
        }

        if (MaxRequestBodyBytes < 0)
        {
            errors.Add("MaxRequestBodyBytes: значение не может быть отрицательным.");
        }

        if (ShutdownTimeoutSeconds < 0)
        {
            errors.Add("ShutdownTimeoutSeconds: значение не может быть отрицательным.");
        }

        return errors;
    }

    /// <summary>Выбрасывает исключение со списком всех ошибок, если настройки некорректны.</summary>
    public void EnsureValid()
    {
        IReadOnlyList<string> errors = Validate();
        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                "Некорректные настройки сервера:" + Environment.NewLine + string.Join(Environment.NewLine, errors));
        }
    }

    /// <summary>Преобразует относительный путь из настроек в абсолютный (относительно папки приложения).</summary>
    public string ResolvePath(string path)
    {
        return System.IO.Path.IsPathRooted(path)
            ? System.IO.Path.GetFullPath(path)
            : System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, path));
    }
}
