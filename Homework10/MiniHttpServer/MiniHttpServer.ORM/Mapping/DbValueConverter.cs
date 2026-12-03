using System.Globalization;

namespace MiniHttpServer.ORM.Mapping;

/// <summary>
/// Преобразование значений между типами C# и значениями драйвера базы данных.
/// Поддерживаются простые скалярные типы; навигационные свойства и коллекции в учебной ORM не отображаются.
/// </summary>
public static class DbValueConverter
{
    private static readonly HashSet<Type> SupportedTypes = new()
    {
        typeof(string), typeof(bool), typeof(byte), typeof(short), typeof(int), typeof(long),
        typeof(float), typeof(double), typeof(decimal), typeof(char),
        typeof(DateTime), typeof(DateTimeOffset), typeof(DateOnly), typeof(TimeOnly), typeof(TimeSpan),
        typeof(Guid), typeof(byte[])
    };

    /// <summary>Можно ли сопоставить свойство такого типа со столбцом (учитывается Nullable и enum).</summary>
    public static bool IsSupportedType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        Type underlying = Nullable.GetUnderlyingType(type) ?? type;
        return underlying.IsEnum || SupportedTypes.Contains(underlying);
    }

    /// <summary>
    /// Значение свойства → значение SQL-параметра: enum передаётся числом, char — строкой.
    /// <c>null</c> остаётся <c>null</c> (в DBNull его превращает исполнитель команд).
    /// </summary>
    public static object? ToDbValue(object? value)
    {
        if (value == null)
        {
            return null;
        }

        Type type = value.GetType();
        if (type.IsEnum)
        {
            return Convert.ChangeType(value, Enum.GetUnderlyingType(type), CultureInfo.InvariantCulture);
        }

        if (value is char symbol)
        {
            return symbol.ToString();
        }

        return value;
    }

    /// <summary>
    /// Значение столбца (не DBNull) → значение для свойства типа <paramref name="targetType"/>.
    /// </summary>
    /// <exception cref="InvalidCastException">Преобразование невозможно.</exception>
    /// <exception cref="FormatException">Строка имеет неверный формат.</exception>
    /// <exception cref="OverflowException">Значение не помещается в целевой тип.</exception>
    public static object FromDbValue(object value, Type targetType)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(targetType);

        Type type = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (type.IsInstanceOfType(value))
        {
            return value;
        }

        if (type.IsEnum)
        {
            return value is string text
                ? Enum.Parse(type, text, ignoreCase: true)
                : Enum.ToObject(type, Convert.ToInt64(value, CultureInfo.InvariantCulture));
        }

        if (type == typeof(Guid) && value is string guidText)
        {
            return Guid.Parse(guidText);
        }

        if (type == typeof(DateOnly) && value is DateTime date)
        {
            return DateOnly.FromDateTime(date);
        }

        if (type == typeof(TimeOnly) && value is TimeSpan time)
        {
            return TimeOnly.FromTimeSpan(time);
        }

        if (type == typeof(DateTimeOffset) && value is DateTime dateTime)
        {
            return new DateTimeOffset(dateTime);
        }

        if (type == typeof(char) && value is string symbolText)
        {
            if (symbolText.Length != 1)
            {
                throw new FormatException("Для типа char требуется строка из одного символа.");
            }

            return symbolText[0];
        }

        return Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
    }
}
