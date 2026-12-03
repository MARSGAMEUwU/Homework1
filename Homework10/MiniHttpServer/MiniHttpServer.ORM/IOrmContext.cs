namespace MiniHttpServer.ORM;

/// <summary>
/// Контракт для выполнения базовых CRUD-операций с реляционной базой данных.
/// </summary>
/// <remarks>
/// Поддерживает получение, добавление, изменение и удаление записей с преобразованием между
/// строками таблиц и объектами .NET. Имя таблицы всегда задаёт разработчик (а не HTTP-запрос);
/// все значения передаются SQL-параметрами.
/// </remarks>
public interface IOrmContext
{
    /// <summary>Асинхронно получает все записи указанной таблицы (в порядке первичного ключа Id).</summary>
    /// <typeparam name="T">Тип модели, в которую преобразуются записи.</typeparam>
    /// <param name="tableName">Имя таблицы базы данных.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Коллекция объектов; если таблица пуста — пустая коллекция.</returns>
    /// <exception cref="ArgumentException">Недопустимое имя таблицы.</exception>
    /// <exception cref="OrmException">Ошибка базы данных или сопоставления.</exception>
    Task<IReadOnlyList<T>> GetAllAsync<T>(
        string tableName,
        CancellationToken cancellationToken = default)
        where T : class, new();

    /// <summary>Асинхронно получает запись по первичному ключу Id.</summary>
    /// <returns>Объект или <c>null</c>, если запись не найдена.</returns>
    Task<T?> GetByIdAsync<T>(
        string tableName,
        int id,
        CancellationToken cancellationToken = default)
        where T : class, new();

    /// <summary>
    /// Асинхронно добавляет запись. Столбец Id не передаётся, пока свойство Id равно 0
    /// (значение создаёт база данных); если Id задан явно, он включается в INSERT.
    /// </summary>
    /// <returns>Количество добавленных записей.</returns>
    Task<int> InsertAsync<T>(
        string tableName,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class;

    /// <summary>Асинхронно изменяет запись с указанным Id. Первичный ключ не меняется.</summary>
    /// <returns>Количество изменённых записей (0 — записи с таким Id нет).</returns>
    Task<int> UpdateAsync<T>(
        string tableName,
        int id,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class;

    /// <summary>Асинхронно удаляет запись по первичному ключу Id.</summary>
    /// <returns>Количество удалённых записей (0 — записи с таким Id нет).</returns>
    Task<int> DeleteAsync(
        string tableName,
        int id,
        CancellationToken cancellationToken = default);
}
