namespace MiniHttpServer.Models;

/// <summary>Строка таблицы products.</summary>
public class Product
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }
}
