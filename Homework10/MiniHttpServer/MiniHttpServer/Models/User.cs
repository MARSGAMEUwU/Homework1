namespace MiniHttpServer.Models;

/// <summary>Строка таблицы users. Свойства совпадают со столбцами (регистр не важен).</summary>
public class User
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public int Age { get; set; }
}
