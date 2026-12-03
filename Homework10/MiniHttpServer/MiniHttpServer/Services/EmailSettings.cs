namespace MiniHttpServer.Services;

/// <summary>
/// Параметры отправки почты (раздел "Smtp" файла settings.json).
/// Пароль в файле не хранится: он читается из переменной окружения.
/// </summary>
public sealed class EmailSettings
{
    public const string NetworkMode = "Network";
    public const string PickupDirectoryMode = "PickupDirectory";

    /// <summary>
    /// PickupDirectory — письма сохраняются файлами .eml в каталог (удобно без SMTP-сервера);
    /// Network — отправка на SMTP-сервер (реальный или тестовый вроде smtp4dev / MailHog).
    /// </summary>
    public string DeliveryMode { get; set; } = PickupDirectoryMode;

    public string PickupDirectory { get; set; } = "outbox";

    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 1025;

    public bool UseSsl { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string PasswordEnvironmentVariable { get; set; } = "MINIHTTPSERVER_SMTP_PASSWORD";

    public string FromAddress { get; set; } = "noreply@minihttpserver.local";

    public string ToAddress { get; set; } = "student@minihttpserver.local";

    public int TimeoutSeconds { get; set; } = 15;

    public bool IsNetworkMode => string.Equals(DeliveryMode, NetworkMode, StringComparison.OrdinalIgnoreCase);

    /// <summary>Пароль SMTP из переменной окружения (null, если не задан).</summary>
    public string? GetPassword()
    {
        return string.IsNullOrWhiteSpace(PasswordEnvironmentVariable)
            ? null
            : Environment.GetEnvironmentVariable(PasswordEnvironmentVariable);
    }
}
