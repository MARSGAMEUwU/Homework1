namespace MiniHttpServer.Services;

/// <summary>Исходящее письмо. Если адресат не указан, используется адрес из настроек.</summary>
public sealed record EmailMessage(string Subject, string Body, string? To = null);
