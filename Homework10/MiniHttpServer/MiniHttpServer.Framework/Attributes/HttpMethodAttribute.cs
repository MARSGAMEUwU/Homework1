namespace MiniHttpServer.Framework.Attributes;

/// <summary>
/// Базовый атрибут HTTP-метода действия контроллера.
/// Чтобы поддержать новый HTTP-метод (PUT, DELETE…), достаточно унаследоваться от него.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public abstract class HttpMethodAttribute : Attribute
{
    protected HttpMethodAttribute(string httpMethod)
    {
        HttpMethod = httpMethod;
    }

    /// <summary>HTTP-метод в верхнем регистре, например GET.</summary>
    public string HttpMethod { get; }
}
