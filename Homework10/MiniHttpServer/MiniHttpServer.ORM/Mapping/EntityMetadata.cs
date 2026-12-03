using System.Collections.Concurrent;
using System.Reflection;
using MiniHttpServer.ORM.Sql;

namespace MiniHttpServer.ORM.Mapping;

/// <summary>Сопоставление одного свойства модели с одним столбцом таблицы.</summary>
public sealed class ColumnMap
{
    public ColumnMap(PropertyInfo property, string columnName, bool isKey)
    {
        Property = property;
        ColumnName = columnName;
        IsKey = isKey;
    }

    /// <summary>Свойство модели.</summary>
    public PropertyInfo Property { get; }

    /// <summary>Имя столбца (после применения <see cref="OrmNamingPolicy"/>), без кавычек.</summary>
    public string ColumnName { get; }

    /// <summary>Свойство является первичным ключом Id.</summary>
    public bool IsKey { get; }

    public object? GetValue(object entity) => Property.GetValue(entity);

    public void SetValue(object entity, object? value) => Property.SetValue(entity, value);
}

/// <summary>
/// Описание модели для ORM: какие свойства отображаются на столбцы и под какими именами.
/// Строится через Reflection один раз на тип и правило именования (см. <see cref="EntityMetadataProvider"/>).
/// </summary>
public sealed class EntityMetadata
{
    /// <summary>Имя свойства-первичного ключа.</summary>
    public const string KeyPropertyName = "Id";

    private EntityMetadata(Type entityType, IReadOnlyList<ColumnMap> columns, ColumnMap? key, string keyColumnName)
    {
        EntityType = entityType;
        Columns = columns;
        Key = key;
        KeyColumnName = keyColumnName;
    }

    /// <summary>Тип модели.</summary>
    public Type EntityType { get; }

    /// <summary>Все отображаемые свойства в порядке объявления (свойства базовых классов — первыми).</summary>
    public IReadOnlyList<ColumnMap> Columns { get; }

    /// <summary>Свойство Id типа int или <c>null</c>, если в модели его нет.</summary>
    public ColumnMap? Key { get; }

    /// <summary>Имя столбца первичного ключа: по умолчанию «id».</summary>
    public string KeyColumnName { get; }

    /// <summary>Столбцы без первичного ключа — их значения попадают в SET и VALUES.</summary>
    public IEnumerable<ColumnMap> NonKeyColumns => Columns.Where(column => !column.IsKey);

    /// <summary>Строит описание модели.</summary>
    /// <exception cref="OrmMappingException">Нет подходящих свойств, недопустимые или повторяющиеся имена столбцов.</exception>
    public static EntityMetadata Create(Type entityType, OrmNamingPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(entityType);

        string keyColumnName = SqlIdentifier.ApplyPolicy(KeyPropertyName, policy);
        var columns = new List<ColumnMap>();
        var usedNames = new HashSet<string>(StringComparer.Ordinal);
        ColumnMap? key = null;

        IEnumerable<PropertyInfo> properties = entityType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(IsMappable)
            .OrderBy(DepthOf)
            .ThenBy(property => property.MetadataToken);

        foreach (PropertyInfo property in properties)
        {
            bool isKey = key == null
                && property.PropertyType == typeof(int)
                && string.Equals(property.Name, KeyPropertyName, StringComparison.OrdinalIgnoreCase);

            string columnName;
            OrmColumnAttribute? attribute = property.GetCustomAttribute<OrmColumnAttribute>();

            if (isKey)
            {
                if (attribute != null)
                {
                    throw new OrmMappingException(
                        $"Свойство {entityType.Name}.{property.Name} — первичный ключ, его столбец всегда называется «{keyColumnName}».");
                }

                columnName = keyColumnName;
            }
            else
            {
                string rawName = attribute?.Name ?? property.Name;
                if (!SqlIdentifier.IsValidPart(rawName))
                {
                    throw new OrmMappingException(
                        $"Имя столбца «{rawName}» (свойство {entityType.Name}.{property.Name}) недопустимо: " +
                        "разрешены латинские буквы, цифры и «_», не более 63 символов, первый символ — не цифра. " +
                        "Задайте допустимое имя через [OrmColumn] или исключите свойство через [OrmIgnore].");
                }

                columnName = SqlIdentifier.ApplyPolicy(rawName, policy);
            }

            if (!usedNames.Add(columnName))
            {
                throw new OrmMappingException(
                    $"В модели {entityType.Name} два свойства сопоставлены со столбцом «{columnName}».");
            }

            var map = new ColumnMap(property, columnName, isKey);
            columns.Add(map);
            if (isKey)
            {
                key = map;
            }
        }

        if (columns.Count == 0)
        {
            throw new OrmMappingException(
                $"В модели {entityType.Name} нет публичных свойств простых типов с get и set — сопоставлять нечего.");
        }

        if (key == null && columns.Any(column => column.ColumnName == keyColumnName))
        {
            throw new OrmMappingException(
                $"Столбец «{keyColumnName}» зарезервирован для первичного ключа (свойство Id типа int).");
        }

        return new EntityMetadata(entityType, columns, key, keyColumnName);
    }

    private static bool IsMappable(PropertyInfo property)
    {
        return property.GetIndexParameters().Length == 0
            && property.GetMethod is { IsPublic: true }
            && property.SetMethod is { IsPublic: true }
            && property.GetCustomAttribute<OrmIgnoreAttribute>() == null
            && DbValueConverter.IsSupportedType(property.PropertyType);
    }

    private static int DepthOf(PropertyInfo property)
    {
        int depth = 0;
        for (Type? type = property.DeclaringType; type?.BaseType != null; type = type.BaseType)
        {
            depth++;
        }

        return depth;
    }
}

/// <summary>Потокобезопасный кэш <see cref="EntityMetadata"/>: Reflection выполняется один раз на тип.</summary>
public static class EntityMetadataProvider
{
    private static readonly ConcurrentDictionary<(Type, OrmNamingPolicy), EntityMetadata> Cache = new();

    public static EntityMetadata Get(Type entityType, OrmNamingPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(entityType);
        return Cache.GetOrAdd((entityType, policy), static key => EntityMetadata.Create(key.Item1, key.Item2));
    }

    public static EntityMetadata Get<T>(OrmNamingPolicy policy) => Get(typeof(T), policy);
}
