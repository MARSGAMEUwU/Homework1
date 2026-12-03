namespace MiniHttpServer.Framework.Attributes;

/// <summary>Разрешает вызов метода контроллера по HTTP POST.</summary>
public sealed class PostAttribute : HttpMethodAttribute
{
    public PostAttribute()
        : base("POST")
    {
    }
}
