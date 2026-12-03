using System.Collections;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;
using MiniHttpServer.HtmlTemplating.Parsing;

namespace MiniHttpServer.HtmlTemplating;

/// <summary>
/// Вычисляет дерево шаблона для конкретной модели данных.
/// Экземпляр создаётся на каждый рендеринг и не разделяется между потоками.
/// </summary>
internal sealed class TemplateEvaluator
{
    private sealed class Scope
    {
        public Scope(Scope? parent, string name, object? value)
        {
            Parent = parent;
            Name = name;
            Value = value;
        }

        private Scope? Parent { get; }

        private string Name { get; }

        private object? Value { get; }

        public bool TryGet(string name, out object? value)
        {
            for (Scope? scope = this; scope != null; scope = scope.Parent)
            {
                if (scope.Name == name)
                {
                    value = scope.Value;
                    return true;
                }
            }

            value = null;
            return false;
        }
    }

    private readonly object _model;

    public TemplateEvaluator(object model)
    {
        _model = model;
    }

    public string Render(IReadOnlyList<TemplateNode> nodes, int capacityHint)
    {
        var builder = new StringBuilder(capacityHint);
        RenderNodes(nodes, null, builder);
        return builder.ToString();
    }

    private void RenderNodes(IReadOnlyList<TemplateNode> nodes, Scope? scope, StringBuilder builder)
    {
        foreach (TemplateNode node in nodes)
        {
            switch (node)
            {
                case TextNode text:
                    builder.Append(text.Text);
                    break;

                case VariableNode variable:
                    builder.Append(Format(Resolve(variable.Path, scope, variable.Line)));
                    break;

                case IfNode conditional:
                {
                    bool condition = IsTruthy(Resolve(conditional.Path, scope, conditional.Line));
                    if (conditional.Negate)
                    {
                        condition = !condition;
                    }

                    RenderNodes(condition ? conditional.Then : conditional.Else, scope, builder);
                    break;
                }

                case ForEachNode loop:
                    RenderLoop(loop, scope, builder);
                    break;
            }
        }
    }

    private void RenderLoop(ForEachNode loop, Scope? scope, StringBuilder builder)
    {
        object? collection = Resolve(loop.CollectionPath, scope, loop.Line);
        if (collection == null)
        {
            return;
        }

        if (collection is string || collection is not IEnumerable items)
        {
            throw new TemplateRenderException(
                $"Выражение '{loop.CollectionPath}' имеет тип '{collection.GetType().Name}' и не является коллекцией",
                loop.Line);
        }

        foreach (object? item in items)
        {
            RenderNodes(loop.Body, new Scope(scope, loop.VariableName, item), builder);
        }
    }

    private object? Resolve(string path, Scope? scope, int line)
    {
        string[] parts = path.Split('.');
        object? current;

        if (scope != null && scope.TryGet(parts[0], out object? variable))
        {
            current = variable;
        }
        else
        {
            current = GetMember(_model, parts[0], path, line);
        }

        for (int i = 1; i < parts.Length; i++)
        {
            if (current == null)
            {
                return null;
            }

            current = GetMember(current, parts[i], path, line);
        }

        return current;
    }

    private static object? GetMember(object target, string name, string path, int line)
    {
        try
        {
            if (MemberAccessor.TryGetMember(target, name, out object? value))
            {
                return value;
            }
        }
        catch (TargetInvocationException ex)
        {
            throw new TemplateRenderException(
                $"Ошибка при чтении свойства '{name}' (выражение '{path}'): {ex.InnerException?.Message ?? ex.Message}",
                line,
                ex.InnerException ?? ex);
        }

        throw new TemplateRenderException(
            $"Свойство '{name}' не найдено у типа '{target.GetType().Name}' (выражение '{path}')",
            line);
    }

    private static bool IsTruthy(object? value)
    {
        switch (value)
        {
            case null:
                return false;
            case bool flag:
                return flag;
            case string text:
                return text.Length > 0;
            case byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal:
                return Convert.ToDouble(value, CultureInfo.InvariantCulture) != 0d;
            case IEnumerable sequence:
            {
                IEnumerator enumerator = sequence.GetEnumerator();
                try
                {
                    return enumerator.MoveNext();
                }
                finally
                {
                    (enumerator as IDisposable)?.Dispose();
                }
            }
            default:
                return true;
        }
    }

    private static string Format(object? value)
    {
        string text = value switch
        {
            null => string.Empty,
            string s => s,
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty
        };

        // Все значения модели кодируются: пользовательские данные не должны
        // интерпретироваться браузером как HTML-теги или скрипты.
        return WebUtility.HtmlEncode(text);
    }
}
