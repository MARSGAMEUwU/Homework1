namespace MiniHttpServer.ORM;

/// <summary>Определяет асинхронные CRUD-операции с таблицами реляционной базы данных.</summary>
/// <remarks>
/// Имена таблиц задаёт разработчик. Свойства модели соответствуют скалярным столбцам по имени.
/// Первичный ключ Id имеет тип int. При изменении данных значения передаются через SQL-параметры.
/// </remarks>
public interface IOrmContext
{
    /// <summary>Получает все записи таблицы.</summary>
    /// <typeparam name="T">Модель с публичным конструктором без параметров и записываемыми свойствами.</typeparam>
    /// <param name="tableName">Имя таблицы.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Список объектов модели. Для пустой таблицы список пуст.</returns>
    Task<IReadOnlyList<T>> GetAllAsync<T>(
        string tableName,
        CancellationToken cancellationToken = default)
        where T : class, new();

    /// <summary>Получает запись по первичному ключу Id.</summary>
    /// <typeparam name="T">Тип модели.</typeparam>
    /// <param name="tableName">Имя таблицы.</param>
    /// <param name="id">Значение первичного ключа.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Объект модели или null, если запись отсутствует.</returns>
    Task<T?> GetByIdAsync<T>(string tableName, int id, CancellationToken cancellationToken = default)
        where T : class, new();

    /// <summary>Добавляет запись в таблицу.</summary>
    /// <typeparam name="T">Тип добавляемой модели.</typeparam>
    /// <param name="tableName">Имя таблицы.</param>
    /// <param name="entity">Модель со значениями новой записи.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Количество добавленных записей.</returns>
    Task<int> InsertAsync<T>(
        string tableName,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class;

    /// <summary>Обновляет запись по первичному ключу.</summary>
    /// <typeparam name="T">Тип обновляемой модели.</typeparam>
    /// <param name="tableName">Имя таблицы.</param>
    /// <param name="id">Значение первичного ключа Id.</param>
    /// <param name="entity">Модель с новыми значениями полей.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Количество обновлённых записей.</returns>
    Task<int> UpdateAsync<T>(
        string tableName,
        int id,
        T entity,
        CancellationToken cancellationToken = default)
        where T : class;

    /// <summary>Удаляет запись по первичному ключу.</summary>
    /// <param name="tableName">Имя таблицы.</param>
    /// <param name="id">Значение первичного ключа Id.</param>
    /// <param name="cancellationToken">Токен отмены операции.</param>
    /// <returns>Количество удалённых записей.</returns>
    Task<int> DeleteAsync(
        string tableName,
        int id,
        CancellationToken cancellationToken = default);
}
