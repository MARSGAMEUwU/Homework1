namespace MiniHttpServer.Framework.Attributes;

/// <summary>Разрешает вызов метода контроллера по HTTP GET.</summary>
public sealed class GetAttribute : HttpMethodAttribute
{
    public GetAttribute()
        : base("GET")
    {
    }
}
