namespace MiniHttpServer.Framework.Attributes;

/// <summary>
/// Указывает, что выполнение метода контроллера (или всех методов контроллера, если атрибут стоит на классе)
/// разрешено только аутентифицированному пользователю, то есть владельцу действующего сеанса.
/// Без сеанса сервер отвечает 401 Unauthorized, и метод не вызывается.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class AuthorizeAttribute : Attribute
{
}
