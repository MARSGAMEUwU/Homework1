namespace MiniHttpServer.Framework.Attributes;

/// <summary>Помечает класс как HTTP-контроллер. Маршруты строятся по схеме /{controller}/{method}.</summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class ControllerAttribute : Attribute
{
}
