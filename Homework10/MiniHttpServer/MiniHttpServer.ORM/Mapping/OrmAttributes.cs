namespace MiniHttpServer.ORM.Mapping;

/// <summary>Задаёт имя столбца, если оно отличается от имени свойства. Нельзя применять к свойству Id.</summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class OrmColumnAttribute : Attribute
{
    public OrmColumnAttribute(string name)
    {
        Name = name;
    }

    /// <summary>Имя столбца.</summary>
    public string Name { get; }
}

/// <summary>Исключает свойство из сопоставления со столбцами.</summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class OrmIgnoreAttribute : Attribute
{
}
