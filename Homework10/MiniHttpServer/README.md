# MiniHttpServer

Учебный HTTP-сервер на C# (.NET 8, `HttpListener`) — итоговое состояние после HomeWork 2–10 (добавлены своя мини-ORM, PostgreSQL, Cookie, сеансы и `[Authorize]`).

## Запуск

```bash
dotnet run --project MiniHttpServer
```

Сервер слушает адрес из `MiniHttpServer/settings.json` (по умолчанию `http://127.0.0.1:8888/`).
Команды в консоли: `status`, `help`, `stop` (`exit`, `quit`). Ctrl+C тоже останавливает сервер корректно.
Путь к другому файлу настроек: переменная окружения `MINIHTTPSERVER_SETTINGS`.

## База данных (PostgreSQL)

Нужен PostgreSQL 14+ (проверено на 16). Таблицы `users` и `products` создаёт идемпотентный скрипт
`database/postgres-init.sql` (повторный запуск ничего не ломает и не дублирует тестовые данные).

```bash
createdb orisdb
psql -d orisdb -f database/postgres-init.sql
# или через Docker (пароль задаётся только переменной окружения, в файлах его нет):
POSTGRES_PASSWORD=ваш_пароль docker compose up -d
```

Строка подключения лежит в `MiniHttpServer/settings.json` (`ConnectionString`, **без пароля**).
Пароль — переменная окружения `PGPASSWORD`; всю строку целиком можно заменить переменной
`MINIHTTPSERVER_CONNECTION_STRING`. Если база недоступна, сервер всё равно стартует: страницы
без БД работают, а страницы с БД отвечают 500 (подробности только в логе).

Проверка вручную: `/user/list` — таблица с формами «Сохранить / Удалить» и «Добавить»;
`/product/list`, `/product/details?id=1` — вторая модель (JSON); `POST /product/add|update|delete`.

## ORM (`MiniHttpServer.ORM`)

Библиотека не зависит от HTTP-фреймворка. Интерфейс `IOrmContext`:
`GetAllAsync<T>`, `GetByIdAsync<T>` (`null`, если строки нет), `InsertAsync<T>`, `UpdateAsync<T>`, `DeleteAsync`
(три последних возвращают число затронутых строк; несуществующая строка → `0`).

| Компонент | Роль |
|---|---|
| `SqlIdentifier` | строгая проверка имён таблиц (`^[A-Za-z_][A-Za-z0-9_]*$`, ≤63, допускается `schema.table`), экранирование `"..."` |
| `EntityMetadata` (Reflection, кэш) | свойства ↔ столбцы, ключ `Id` (int); `[OrmColumn]`, `[OrmIgnore]` |
| `SqlBuilder` | тексты INSERT/UPDATE/DELETE/SELECT; значения — только параметрами `@name` |
| `DbValueConverter`, `EntityReader<T>` | типы SQL ↔ C#, NULL, enum, Guid, DateOnly и т. д. |
| `ISqlExecutor` → `AdoNetSqlExecutor` | ADO.NET (`DbConnection/DbCommand/DbDataReader`), драйвер Npgsql, пул соединений |

Имена по умолчанию приводятся к нижнему регистру (так PostgreSQL хранит неэкранированные имена);
режим `OrmNamingPolicy.AsIs` сохраняет регистр. INSERT не передаёт `Id`, если он равен 0
(значение выдаёт БД); UPDATE никогда не меняет ключ. Не отображаются: свойства без публичного
set, индексаторы, коллекции и вложенные классы. Ошибки БД превращаются в `OrmException`.

## Cookie, сеансы и [Authorize]

Сценарий: `POST /auth/login` → сервер создаёт сеанс и ставит Cookie `sessionId` (HttpOnly, Path=/, 30 минут,
`Secure` — если соединение HTTPS) → защищённый маршрут проверяет Cookie → `POST /auth/logout` удаляет сеанс.

| Что | Где |
|---|---|
| `IUserSessionService` (`CreateSession`, `GetUserId`, `RemoveSession`) | `MiniHttpServer.Framework/Authentication` |
| `AuthorizeAttribute` (на методе или на классе) | `MiniHttpServer.Framework/Attributes` |
| `AuthorizationPolicy` — нужен ли вход и есть ли он | `MiniHttpServer.Framework/Authentication` |
| Проверка и ответ `401 Unauthorized` до чтения тела запроса и вызова контроллера | `ControllersHandler` |
| `UserSessionService` — сеансы в `ConcurrentDictionary`, один общий экземпляр | `MiniHttpServer/Services/Authentication` |
| `Login`, `Logout`; `CookieController` (`/cookie/set`, `/cookie/get`, `/cookie/delete`) | `MiniHttpServer/Controllers` |

- Идентификатор сеанса — 256 случайных бит (`RandomNumberGenerator`), а не `Guid`; срок жизни 30 минут, истёкшие сеансы удаляются при обращении и периодически при создании новых.
- Если `[Authorize]` стоит на методе, а `IUserSessionService` не зарегистрирован, ответ 500 и запись в журнале (доступ закрыт).
- Контроллер получает сервис через `SessionService` и `CurrentUserId` (из контейнера зависимостей, который уже был в проекте).
- Учебная учётная запись `student` / `test123` годится только для локальной демонстрации; в реальной системе пользователи лежат в БД, а пароли — в виде хеша. Сеансы живут в памяти и пропадают при перезапуске сервера.
- Попробовать: страница `/Session/` (форма входа и выхода), затем `/user/profile` (без входа — 401).

## Тесты

```bash
dotnet test                                      # все
dotnet test --filter "TestCategory!=Integration" # без тестов с реальным сервером/портом и PostgreSQL
```

Интеграционные тесты ORM запускаются только при заданной переменной
`MINIHTTPSERVER_TEST_CONNECTION_STRING` (**тестовая** база; таблицы создаются с уникальными именами и удаляются),
иначе помечаются как Inconclusive:

```bash
export PGPASSWORD=ваш_пароль
export MINIHTTPSERVER_TEST_CONNECTION_STRING="Host=localhost;Database=orisdb_test;Username=postgres"
dotnet test --filter "TestCategory=Integration"
```

## Структура

| Проект | Назначение |
|---|---|
| `MiniHttpServer` | приложение: `Program`, контроллеры, почтовый сервис, шаблоны, статические сайты |
| `MiniHttpServer.Framework` | сервер, цепочка обработчиков, маршрутизация по атрибутам и Reflection, привязка параметров, результаты (`Html/Json/Text/Redirect/Page`), конфигурация (Singleton), мини-DI |
| `MiniHttpServer.HtmlTemplating` | шаблонизатор: `${a.b}`, `$if/$else/$endif`, `$foreach/$endfor`, HTML-экранирование |
| `MiniHttpServer.ORM` | мини-ORM для PostgreSQL (Reflection, Generics, параметризованный SQL, Npgsql) |
| `*.UnitTests` | MSTest, AAA, имена `Метод_Сценарий_Результат` |

## Цепочка обработки

`Logging → StaticFiles → Controllers → NotFound`

- `/{controller}/{action}` (один сегмент = `Index`), методы помечаются `[Get]` / `[Post]`.
- Параметры берутся из query и тела `application/x-www-form-urlencoded` (тело приоритетнее).
- Ошибки: 400 (плохие параметры), 405 (+`Allow`), 413, 415, 500 (детали только в логе).

## Безопасность и устойчивость

Защита от выхода за корень сайта (path traversal), скрытые файлы не отдаются, значения в шаблонах
экранируются, перевод строк в `Location` и теме письма запрещён, лимит тела запроса,
лимит одновременных запросов, изоляция ошибок одного запроса, корректная остановка с таймаутом.

## Почта

Раздел `Smtp` в `settings.json`. `DeliveryMode`:
- `PickupDirectory` (по умолчанию) — письма пишутся в `outbox/*.eml`, SMTP-сервер не нужен;
- `Network` — отправка на SMTP (например, smtp4dev/MailHog). Пароль — в переменной окружения
  `MINIHTTPSERVER_SMTP_PASSWORD`, в репозиторий не кладётся.

## Примеры

- `GET /test/hello`, `GET /test/details?id=15&name=Alex`, `POST /test/echo`
- `POST /auth/login` (`login`, `password`), `POST /auth/logout`, `GET /cookie/set|get|delete`
- `GET /user/profile` (**нужен вход**), `GET /user/list` — страницы из шаблонов (`list` читает PostgreSQL через ORM)
- `POST /user/add|update|delete`, `GET /user/details?id=1`; `GET /product/list` и др.
- `POST /auth/sendemail` (`demoUser`, `message`) — учебная форма `/DemoLogin/`
