namespace MiniHttpServer.Models;

/// <summary>Проверка данных товара (границы совпадают с ограничениями таблицы products: NUMERIC(12,2), VARCHAR(200)).</summary>
public static class ProductValidator
{
    public const int MaxNameLength = 200;
    public const decimal MaxPrice = 9_999_999_999.99m;

    /// <summary>Возвращает текст ошибки или <c>null</c>, если данные корректны.</summary>
    public static string? Validate(string? name, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Укажите название.";
        }

        if (name.Trim().Length > MaxNameLength)
        {
            return $"Название не длиннее {MaxNameLength} символов.";
        }

        if (price < 0 || price > MaxPrice)
        {
            return $"Цена должна быть от 0 до {MaxPrice.ToString(System.Globalization.CultureInfo.InvariantCulture)}.";
        }

        return null;
    }
}
