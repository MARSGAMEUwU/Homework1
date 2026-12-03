using System.Collections;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace MiniHttpServer.HtmlTemplating;

/// <inheritdoc cref="IHtmlTemplateRenderer"/>
public sealed class HtmlTemplateRenderer : IHtmlTemplateRenderer
{
    private const string PropertyPath = @"\w+(?:\.\w+)*";
    private static readonly Regex Tokens = new(
        @"\$\{(?<value>" + PropertyPath + @")\}|" +
        @"\$if\s*\(\s*(?<condition>" + PropertyPath + @")\s*\)|" +
        @"\$foreach\s*\(\s*var\s+(?<item>\w+)\s+in\s+(?<collection>" + PropertyPath + @")\s*\)|" +
        @"(?<invalidForeach>\$foreach\b)|" +
        @"\$(?:else|endif|endfor)\b");

    /// <inheritdoc/>
    public string RenderFromString(string htmlTemplate, object dataModel)
    {
        ArgumentNullException.ThrowIfNull(htmlTemplate);
        ArgumentNullException.ThrowIfNull(dataModel);
        var output = new StringBuilder();
        var token = Tokens.Match(htmlTemplate);
        int position = 0;
        var nodes = ParseBlock();
        if (token.Success)
            throw new FormatException($"Лишняя директива {token.Value}.");

        Write(nodes, new Dictionary<string, object?>());
        return output.ToString();

        void Advance()
        {
            position = token.Index + token.Length;
            token = token.NextMatch();
        }

        void Consume(string expected)
        {
            if (token.Value != expected)
                throw new FormatException($"Ожидалась директива {expected}.");
            Advance();
        }

        List<Node> ParseBlock()
        {
            var block = new List<Node>();
            while (true)
            {
                int end = token.Success ? token.Index : htmlTemplate.Length;
                if (position < end)
                    block.Add(new Literal(htmlTemplate[position..end]));
                if (!token.Success || token.Value is "$else" or "$endif" or "$endfor")
                    return block;

                if (token.Groups["invalidForeach"].Success)
                    throw new FormatException("Некорректный цикл. Ожидается $foreach(var item in Items).");

                var groups = token.Groups;
                Advance();
                if (groups["value"].Success)
                    block.Add(new Value(groups["value"].Value));
                else if (groups["condition"].Success)
                {
                    var yes = ParseBlock();
                    List<Node> no = [];
                    if (token.Value == "$else")
                    {
                        Advance();
                        no = ParseBlock();
                    }
                    Consume("$endif");
                    block.Add(new Condition(groups["condition"].Value, yes, no));
                }
                else
                {
                    var body = ParseBlock();
                    Consume("$endfor");
                    block.Add(new Loop(groups["item"].Value, groups["collection"].Value, body));
                }
            }
        }

        object? Resolve(string path, Dictionary<string, object?> locals)
        {
            string[] parts = path.Split('.');
            bool local = locals.TryGetValue(parts[0], out var value);
            if (!local)
                value = dataModel;
            for (int i = local ? 1 : 0; i < parts.Length && value is not null; i++)
            {
                var property = value.GetType().GetProperty(parts[i], BindingFlags.Public | BindingFlags.Instance)
                    ?? throw new FormatException($"Свойство {path} не найдено.");
                value = property.GetValue(value);
            }
            return value;
        }

        void Write(List<Node> block, Dictionary<string, object?> locals)
        {
            foreach (var node in block)
            {
                switch (node)
                {
                    case Literal literal:
                        output.Append(literal.Text);
                        break;
                    case Value value:
                        output.Append(WebUtility.HtmlEncode(Resolve(value.Path, locals)?.ToString()));
                        break;
                    case Condition condition:
                        if (Resolve(condition.Path, locals) is not bool flag)
                            throw new FormatException($"Для $if требуется логическое свойство {condition.Path}.");
                        Write(flag ? condition.Yes : condition.No, locals);
                        break;
                    case Loop loop:
                        if (Resolve(loop.Path, locals) is not IEnumerable items)
                            throw new FormatException($"Для $foreach требуется коллекция {loop.Path}.");
                        var scope = new Dictionary<string, object?>(locals);
                        foreach (var item in items)
                        {
                            scope[loop.Item] = item;
                            Write(loop.Body, scope);
                        }
                        break;
                }
            }
        }
    }

    /// <inheritdoc/>
    public string RenderFromFile(string filePath, object dataModel) =>
        RenderFromString(File.ReadAllText(filePath), dataModel);

    /// <inheritdoc/>
    public string RenderToFile(string inputFilePath, string outputFilePath, object dataModel)
    {
        string html = RenderFromFile(inputFilePath, dataModel);
        File.WriteAllText(outputFilePath, html);
        return html;
    }

    private abstract record Node;
    private sealed record Literal(string Text) : Node;
    private sealed record Value(string Path) : Node;
    private sealed record Condition(string Path, List<Node> Yes, List<Node> No) : Node;
    private sealed record Loop(string Item, string Path, List<Node> Body) : Node;
}
