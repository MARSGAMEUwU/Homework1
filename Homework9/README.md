Установит. .NET SDK 10 и PostgreSQL. Запустить PostgreSQL.
Открыть `MiniHttpServer.sln` в Rider. При первом запуске выполнить в терминале из папки решения:

   ```powershell
   psql -h localhost -U postgres -d postgres -f .\OrisDb.sql
   psql -h localhost -U postgres -d OrisDb -f .\Products.sql
   ```

Создать `MiniHttpServer/settings.json` или проверить параметры в существующем файле:

   ```json
   {
     "Host": "127.0.0.1",
     "Port": 8888,
     "Path": "connection",
     "StaticPath": "static",
     "ConnectionString": "Host=localhost;Port=5432;Database=OrisDb;Username=postgres"
   }
   ```

В **Run → Edit Configurations → MiniHttpServer → Environment variables** задать `PGPASSWORD` равным паролю пользователя `postgres`.
Нажать **Run** и открыть [список пользователей](http://127.0.0.1:8888/user/list).
Для остановки ввести `stop` в консоли сервера.