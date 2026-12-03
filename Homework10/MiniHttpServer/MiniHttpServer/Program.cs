using System.Runtime.InteropServices;
using MiniHttpServer.Controllers;
using MiniHttpServer.Framework;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Content;
using MiniHttpServer.Framework.DependencyInjection;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Logging;
using MiniHttpServer.Framework.Routing;
using MiniHttpServer.HtmlTemplating;
using MiniHttpServer.ORM;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Services;
using MiniHttpServer.Services.Authentication;

// Program.cs: только сборка приложения, запуск сервера и чтение команд пользователя.

var logger = new ConsoleServerLogger();

try
{
    ConfigurationManager configuration = ConfigurationManager.Instance;
    ServerSettings settings = configuration.Settings;
    EmailSettings emailSettings = configuration.GetSection<EmailSettings>("Smtp");

    // Строка подключения к PostgreSQL: переменная окружения важнее settings.json (пароль в файл не кладём).
    string connectionString = DatabaseSettings.ResolveConnectionString(settings);
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        logger.Warning("Строка подключения к базе данных не задана (ConnectionString или MINIHTTPSERVER_CONNECTION_STRING): страницы с данными вернут 500.");
    }

    // Контейнер зависимостей: контроллеры получают сервисы через конструктор.
    ServiceContainer services = new ServiceContainer()
        // OrmContext не держит соединений (пул — внутри драйвера), поэтому достаточно одного экземпляра.
        // Создаётся лениво: приложение запускается и без базы данных, а ошибка видна при первом обращении к ней.
        .AddLazySingleton<IOrmContext>(_ => string.IsNullOrWhiteSpace(connectionString)
            ? new OrmContext(new UnconfiguredSqlExecutor())
            : new OrmContext(connectionString))
        // Один общий экземпляр: все запросы должны видеть одни и те же сеансы.
        .AddSingleton<IUserSessionService>(new UserSessionService())
        .AddSingleton<IServerLogger>(logger)
        .AddSingleton(settings)
        .AddSingleton(emailSettings)
        .AddSingleton<IHtmlTemplateRenderer>(new HtmlTemplateRenderer())
        .AddSingleton<IMailTransport>(new SmtpMailTransport(emailSettings))
        .AddLazySingleton<IEmailService>(sp => new EmailService(
            sp.GetRequiredService<EmailSettings>(),
            sp.GetRequiredService<IMailTransport>(),
            sp.GetRequiredService<IServerLogger>()));

    RouteTable routes = RouteTable.FromAssemblies(typeof(TestController).Assembly);
    foreach (RouteDescriptor route in routes.Routes.OrderBy(r => r.ToString(), StringComparer.Ordinal))
    {
        logger.Info($"Маршрут: {route}");
    }

    string publicDirectory = settings.ResolvePath(settings.PublicDirectoryPath);
    if (!Directory.Exists(publicDirectory))
    {
        logger.Warning($"Каталог статических файлов не найден: {publicDirectory}");
    }

    // Цепочка обязанностей: Logging → StaticFiles → Controllers → NotFound.
    RequestHandler chain = HandlerChain.Create(
        new LoggingHandler(logger),
        new StaticFilesHandler(publicDirectory, new MimeTypeProvider(), settings.DefaultDocument, logger),
        new ControllersHandler(routes, services, logger, settings.MaxRequestBodyBytes),
        new NotFoundHandler());

    using var server = new HttpServer(settings, chain, logger);
    server.Start();

    var shutdown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        shutdown.TrySetResult();
    };

    PosixSignalRegistration? sigterm = null;
    try
    {
        sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
        {
            context.Cancel = true;
            shutdown.TrySetResult();
        });
    }
    catch (PlatformNotSupportedException)
    {
        // Сигнал недоступен на этой платформе — остановка по Ctrl+C и команде stop по-прежнему работает.
    }

    Console.WriteLine("Команды: stop (остановить сервер), status, help. Ctrl+C тоже останавливает сервер.");

    _ = Task.Factory.StartNew(
        () => ReadCommands(server, shutdown),
        CancellationToken.None,
        TaskCreationOptions.LongRunning,
        TaskScheduler.Default);

    await shutdown.Task;

    server.Stop();
    sigterm?.Dispose();
    return 0;
}
catch (Exception ex)
{
    logger.Error("Критическая ошибка: сервер не может работать.", ex);
    return 1;
}

static void ReadCommands(HttpServer server, TaskCompletionSource shutdown)
{
    while (!shutdown.Task.IsCompleted)
    {
        string? line;
        try
        {
            line = Console.ReadLine();
        }
        catch (Exception)
        {
            return;
        }

        // null — стандартный ввод закрыт (например, запуск в контейнере): ждём Ctrl+C / SIGTERM.
        if (line == null)
        {
            return;
        }

        switch (line.Trim().ToLowerInvariant())
        {
            case "stop":
            case "exit":
            case "quit":
                server.Stop();
                shutdown.TrySetResult();
                return;

            case "status":
                Console.WriteLine(server.IsRunning ? $"Сервер работает: {server.Prefix}" : "Сервер остановлен.");
                break;

            case "help":
                Console.WriteLine("stop — остановить сервер и выйти; status — состояние сервера; help — эта справка.");
                break;

            case "":
                break;

            default:
                Console.WriteLine("Неизвестная команда. Введите help.");
                break;
        }
    }
}
