using System.Globalization;
using System.Web;
using System.Net;
using System.Reflection;
using System.Text;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.Configuration;

namespace MiniHttpServer.Framework.Handlers;

public class ControllersHandler : RequestHandler
{
    public override async Task HandleAsync(HttpListenerContext context)
    {
        Type? verb = context.Request.HttpMethod switch
        {
            "GET" => typeof(GetAttribute),
            "POST" => typeof(PostAttribute),
            _ => null
        };

        string prefix = "/" + ConfigurationManager.Instance.Settings.Path.Trim('/') + "/";
        string path = context.Request.Url!.AbsolutePath;
        if (verb is null)
        {
            await HandleNextAsync(context);
            return;
        }

        string route = path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? path[prefix.Length..] : path.TrimStart('/');
        string[] parts = route.TrimEnd('/').Split('/');
        if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0)
        {
            await HandleNextAsync(context);
            return;
        }

        Type? controller = typeof(ControllersHandler).Assembly.GetTypes().FirstOrDefault(type =>
            type.IsClass && !type.IsAbstract && !type.ContainsGenericParameters &&
            type.IsDefined(typeof(ControllerAttribute)) &&
            type.Name.Equals(parts[0] + "Controller", StringComparison.OrdinalIgnoreCase));

        MethodInfo? action = controller?.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(method => method.Name.Equals(parts[1], StringComparison.OrdinalIgnoreCase) &&
                method.IsDefined(verb) && !method.ContainsGenericParameters);

        if (action is null)
        {
            await HandleNextAsync(context);
            return;
        }

        using HttpListenerResponse response = context.Response;
        response.Headers[HttpResponseHeader.Server] = "MiniHttpServer";
        response.ContentType = "text/plain; charset=utf-8";
        var values = verb == typeof(PostAttribute) ? new System.Collections.Specialized.NameValueCollection() : context.Request.QueryString;
        if (verb == typeof(PostAttribute) && context.Request.HasEntityBody)
        {
            string? mediaType = context.Request.ContentType?.Split(';')[0].Trim();
            if (!string.Equals(mediaType, "application/x-www-form-urlencoded", StringComparison.OrdinalIgnoreCase))
            {
                BadRequest(response, "Ожидается форма application/x-www-form-urlencoded.");
                return;
            }

            using var reader = new StreamReader(context.Request.InputStream, context.Request.ContentEncoding);
            string body = await reader.ReadToEndAsync();
            values = HttpUtility.ParseQueryString(body, context.Request.ContentEncoding);
        }
        ParameterInfo[] parameters = action.GetParameters();
        object?[] arguments = new object?[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo parameter = parameters[i];
            string? value = values[parameter.Name!];
            if (value is null && parameter.HasDefaultValue)
            {
                arguments[i] = parameter.DefaultValue;
                continue;
            }

            string? error = null;
            if (value is null)
                error = $"Отсутствует параметр {parameter.Name}.";
            else
            {
                try
                {
                    Type type = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
                    arguments[i] = Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
                }
                catch (Exception ex) when (ex is FormatException or OverflowException or InvalidCastException)
                {
                    error = $"Некорректное значение параметра {parameter.Name}.";
                }
            }

            if (error is not null)
            {
                BadRequest(response, error);
                return;
            }
        }

        try
        {
            if (!typeof(IHttpResult).IsAssignableFrom(action.ReturnType))
                throw new InvalidOperationException("Метод контроллера должен возвращать IHttpResult.");

            object? instance = Activator.CreateInstance(controller!, context);
            if (action.Invoke(instance, arguments) is not IHttpResult result)
                throw new InvalidOperationException("Метод контроллера вернул пустой результат.");

            await result.ExecuteAsync(response);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is HttpRequestException { StatusCode: not null } error)
        {
            response.StatusCode = (int)error.StatusCode.Value;
            response.Close(Encoding.UTF8.GetBytes(error.Message), true);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка контроллера: {ex.GetBaseException().Message}");
            try
            {
                response.StatusCode = (int)HttpStatusCode.InternalServerError;
                response.ContentLength64 = 0;
            }
            catch (InvalidOperationException)
            {
                response.Abort();
            }
        }
    }

    private static void BadRequest(HttpListenerResponse response, string message)
    {
        response.StatusCode = (int)HttpStatusCode.BadRequest;
        response.Close(Encoding.UTF8.GetBytes(message), true);
    }
}
