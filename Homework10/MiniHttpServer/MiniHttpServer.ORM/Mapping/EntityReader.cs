using System.Data;

namespace MiniHttpServer.ORM.Mapping;

/// <summary>
/// Преобразует строки результата запроса в объекты <typeparamref name="T"/>.
/// Сопоставление столбцов со свойствами выполняется один раз для результата (по именам без учёта регистра),
/// затем одинаково применяется к каждой строке. Столбцы без свойства и свойства без столбца пропускаются.
/// </summary>
/// <typeparam name="T">Тип модели.</typeparam>
public sealed class EntityReader<T>
    where T : class, new()
{
    private readonly (ColumnMap Column, int Ordinal)[] _bindings;

    /// <param name="metadata">Описание модели.</param>
    /// <param name="record">Читатель (или любая запись), у которой известны имена столбцов результата.</param>
    public EntityReader(EntityMetadata metadata, IDataRecord record)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(record);

        var ordinals = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < record.FieldCount; index++)
        {
            ordinals[record.GetName(index)] = index;
        }

        _bindings = metadata.Columns
            .Where(column => ordinals.ContainsKey(column.ColumnName))
            .Select(column => (column, ordinals[column.ColumnName]))
            .ToArray();
    }

    /// <summary>Создаёт объект из текущей строки.</summary>
    /// <exception cref="OrmMappingException">Значение не удалось преобразовать в тип свойства.</exception>
    public T Read(IDataRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        var entity = new T();

        foreach ((ColumnMap column, int ordinal) in _bindings)
        {
            Type propertyType = column.Property.PropertyType;

            if (record.IsDBNull(ordinal))
            {
                // NULL: ссылочным и nullable-свойствам присваиваем null, для остальных остаётся значение по умолчанию.
                if (!propertyType.IsValueType || Nullable.GetUnderlyingType(propertyType) != null)
                {
                    column.SetValue(entity, null);
                }

                continue;
            }

            object raw = record.GetValue(ordinal);

            try
            {
                column.SetValue(entity, DbValueConverter.FromDbValue(raw, propertyType));
            }
            catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException or ArgumentException)
            {
                throw new OrmMappingException(
                    $"Не удалось преобразовать значение столбца «{column.ColumnName}» ({raw.GetType().Name}) " +
                    $"в свойство {typeof(T).Name}.{column.Property.Name} ({propertyType.Name}).",
                    ex);
            }
        }

        return entity;
    }

    /// <summary>Читает все оставшиеся строки (синхронный вариант для тестов и небольших результатов).</summary>
    public List<T> ReadAll(IDataReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);

        var result = new List<T>();
        while (reader.Read())
        {
            result.Add(Read(reader));
        }

        return result;
    }
}
