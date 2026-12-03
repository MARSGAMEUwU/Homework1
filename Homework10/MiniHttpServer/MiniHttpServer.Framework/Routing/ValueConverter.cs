using System.Globalization;

namespace MiniHttpServer.Framework.Routing;

/// <summary>Преобразует строковые значения запроса в типы параметров методов контроллеров.</summary>
public static class ValueConverter
{
    /// <summary>Пытается преобразовать строку в указанный тип (культура — инвариантная).</summary>
    /// <returns>false, если значение нельзя преобразовать или тип не поддерживается.</returns>
    public static bool TryConvert(string raw, Type targetType, out object? value)
    {
        value = null;
        Type type = Nullable.GetUnderlyingType(targetType) ?? targetType;
        CultureInfo culture = CultureInfo.InvariantCulture;

        if (type == typeof(string))
        {
            value = raw;
            return true;
        }

        if (type == typeof(int))
        {
            if (int.TryParse(raw, NumberStyles.Integer, culture, out int parsed))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        if (type == typeof(long))
        {
            if (long.TryParse(raw, NumberStyles.Integer, culture, out long parsed))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        if (type == typeof(short))
        {
            if (short.TryParse(raw, NumberStyles.Integer, culture, out short parsed))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        if (type == typeof(byte))
        {
            if (byte.TryParse(raw, NumberStyles.Integer, culture, out byte parsed))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        if (type == typeof(double))
        {
            if (double.TryParse(raw, NumberStyles.Float, culture, out double parsed))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        if (type == typeof(float))
        {
            if (float.TryParse(raw, NumberStyles.Float, culture, out float parsed))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        if (type == typeof(decimal))
        {
            if (decimal.TryParse(raw, NumberStyles.Number, culture, out decimal parsed))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        if (type == typeof(bool))
        {
            switch (raw.Trim().ToLowerInvariant())
            {
                case "true":
                case "on":
                case "1":
                case "yes":
                    value = true;
                    return true;
                case "false":
                case "off":
                case "0":
                case "no":
                    value = false;
                    return true;
                default:
                    return false;
            }
        }

        if (type == typeof(Guid))
        {
            if (Guid.TryParse(raw, out Guid parsed))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        if (type == typeof(DateTime))
        {
            if (DateTime.TryParse(raw, culture, DateTimeStyles.RoundtripKind, out DateTime parsed))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        if (type.IsEnum)
        {
            if (Enum.TryParse(type, raw, ignoreCase: true, out object? parsed) && parsed != null
                && (Enum.IsDefined(type, parsed) || type.IsDefined(typeof(FlagsAttribute), false)))
            {
                value = parsed;
                return true;
            }

            return false;
        }

        return false;
    }
}
