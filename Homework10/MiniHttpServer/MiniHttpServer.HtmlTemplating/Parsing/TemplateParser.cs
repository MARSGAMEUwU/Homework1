using System.Text.RegularExpressions;

namespace MiniHttpServer.HtmlTemplating.Parsing;

/// <summary>
/// Разбирает текст шаблона в дерево узлов. Не обращается к модели данных,
/// поэтому синтаксические ошибки обнаруживаются до начала рендеринга.
/// </summary>
internal static class TemplateParser
{
    private const int MaxNestingDepth = 64;

    private const string NotWord = @"(?![A-Za-z0-9_])";

    // Порядок альтернатив важен: сначала корректные конструкции, затем «плохие».
    private static readonly Regex TokenRegex = new(
        @"(?<esc>\$\$)(?=\{|if\(|foreach\(|else" + NotWord + "|endif" + NotWord + "|endfor" + NotWord + @")" +
        @"|\$\{(?<var>[^}\r\n]*)\}" +
        @"|\$if\((?<if>[^)\r\n]*)\)" +
        @"|\$foreach\((?<each>[^)\r\n]*)\)" +
        @"|(?<else>\$else" + NotWord + ")" +
        @"|(?<endif>\$endif" + NotWord + ")" +
        @"|(?<endfor>\$endfor" + NotWord + ")" +
        @"|(?<bad>\$\{|\$(?:if|foreach)\(|\$(?:if|foreach)" + NotWord + ")",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex PathRegex = new(
        @"^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ForEachRegex = new(
        @"^(?:var\s+)?(?<name>[A-Za-z_][A-Za-z0-9_]*)\s+in\s+(?<path>\S+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private sealed class Frame
    {
        public Frame(IfNode? ifNode, ForEachNode? forEachNode, List<TemplateNode> parent, int line)
        {
            IfNode = ifNode;
            ForEachNode = forEachNode;
            Parent = parent;
            Line = line;
        }

        public IfNode? IfNode { get; }

        public ForEachNode? ForEachNode { get; }

        public List<TemplateNode> Parent { get; }

        public int Line { get; }

        public bool ElseSeen { get; set; }

        public string Description => IfNode != null
            ? $"$if({(IfNode.Negate ? "!" : string.Empty)}{IfNode.Path})"
            : $"$foreach(var {ForEachNode!.VariableName} in {ForEachNode.CollectionPath})";

        public string ExpectedClosing => IfNode != null ? "$endif" : "$endfor";
    }

    public static IReadOnlyList<TemplateNode> Parse(string template)
    {
        var root = new List<TemplateNode>();
        var stack = new Stack<Frame>();
        List<TemplateNode> current = root;
        int position = 0;

        foreach (Match match in TokenRegex.Matches(template))
        {
            int start = match.Index;
            int end = match.Index + match.Length;
            int line = LineOf(template, match.Index);

            bool isBlock = match.Groups["if"].Success
                || match.Groups["each"].Success
                || match.Groups["else"].Success
                || match.Groups["endif"].Success
                || match.Groups["endfor"].Success;

            if (isBlock)
            {
                ExtendToWholeLine(template, position, ref start, ref end);
            }

            if (start > position)
            {
                current.Add(new TextNode(template.Substring(position, start - position)));
            }

            position = end;

            if (match.Groups["esc"].Success)
            {
                current.Add(new TextNode("$"));
            }
            else if (match.Groups["var"].Success)
            {
                string path = match.Groups["var"].Value.Trim();
                RequirePath(path, match.Value, line);
                current.Add(new VariableNode(path, line));
            }
            else if (match.Groups["if"].Success)
            {
                string condition = match.Groups["if"].Value.Trim();
                bool negate = condition.StartsWith('!');
                if (negate)
                {
                    condition = condition.Substring(1).Trim();
                }

                RequirePath(condition, match.Value, line);
                EnsureDepth(stack, line);

                var node = new IfNode(condition, negate, line);
                current.Add(node);
                stack.Push(new Frame(node, null, current, line));
                current = node.Then;
            }
            else if (match.Groups["else"].Success)
            {
                if (stack.Count == 0 || stack.Peek().IfNode == null)
                {
                    throw new TemplateSyntaxException("Конструкция $else найдена вне блока $if", line);
                }

                Frame frame = stack.Peek();
                if (frame.ElseSeen)
                {
                    throw new TemplateSyntaxException(
                        $"Повторная конструкция $else внутри {frame.Description}", line);
                }

                frame.ElseSeen = true;
                current = frame.IfNode!.Else;
            }
            else if (match.Groups["endif"].Success)
            {
                if (stack.Count == 0)
                {
                    throw new TemplateSyntaxException("Конструкция $endif найдена без соответствующего $if", line);
                }

                Frame frame = stack.Peek();
                if (frame.IfNode == null)
                {
                    throw new TemplateSyntaxException(
                        $"Ожидалась конструкция $endfor для {frame.Description} (строка {frame.Line}), но найдена $endif",
                        line);
                }

                stack.Pop();
                current = frame.Parent;
            }
            else if (match.Groups["each"].Success)
            {
                string header = match.Groups["each"].Value.Trim();
                Match each = ForEachRegex.Match(header);
                if (!each.Success || !PathRegex.IsMatch(each.Groups["path"].Value))
                {
                    throw new TemplateSyntaxException(
                        $"Некорректная конструкция '{match.Value}'. Ожидается: $foreach(var item in Items)", line);
                }

                EnsureDepth(stack, line);

                var node = new ForEachNode(each.Groups["name"].Value, each.Groups["path"].Value, line);
                current.Add(node);
                stack.Push(new Frame(null, node, current, line));
                current = node.Body;
            }
            else if (match.Groups["endfor"].Success)
            {
                if (stack.Count == 0)
                {
                    throw new TemplateSyntaxException("Конструкция $endfor найдена без соответствующего $foreach", line);
                }

                Frame frame = stack.Peek();
                if (frame.ForEachNode == null)
                {
                    throw new TemplateSyntaxException(
                        $"Ожидалась конструкция $endif для {frame.Description} (строка {frame.Line}), но найдена $endfor",
                        line);
                }

                stack.Pop();
                current = frame.Parent;
            }
            else
            {
                throw new TemplateSyntaxException(
                    $"Некорректная конструкция шаблона: '{Preview(template, match.Index)}'", line);
            }
        }

        if (position < template.Length)
        {
            current.Add(new TextNode(template.Substring(position)));
        }

        if (stack.Count > 0)
        {
            Frame unclosed = stack.Peek();
            throw new TemplateSyntaxException(
                $"Отсутствует закрывающая конструкция {unclosed.ExpectedClosing} для {unclosed.Description}",
                unclosed.Line);
        }

        return root;
    }

    private static void RequirePath(string path, string source, int line)
    {
        if (!PathRegex.IsMatch(path))
        {
            throw new TemplateSyntaxException(
                $"Некорректное выражение в '{source}': ожидается имя свойства или путь вида User.Name", line);
        }
    }

    private static void EnsureDepth(Stack<Frame> stack, int line)
    {
        if (stack.Count >= MaxNestingDepth)
        {
            throw new TemplateSyntaxException(
                $"Превышена максимальная глубина вложенности конструкций ({MaxNestingDepth})", line);
        }
    }

    private static int LineOf(string text, int index)
    {
        int line = 1;
        for (int i = 0; i < index; i++)
        {
            if (text[i] == '\n')
            {
                line++;
            }
        }

        return line;
    }

    private static string Preview(string text, int index)
    {
        int length = Math.Min(24, text.Length - index);
        string chunk = text.Substring(index, length);
        int eol = chunk.IndexOfAny(new[] { '\r', '\n' });
        return eol >= 0 ? chunk.Substring(0, eol) : chunk;
    }

    /// <summary>
    /// Если директива занимает строку целиком (кроме пробелов и табуляций),
    /// расширяет её границы на всю строку вместе с переводом строки,
    /// чтобы в итоговом HTML не оставалось пустых строк.
    /// </summary>
    private static void ExtendToWholeLine(string text, int minStart, ref int start, ref int end)
    {
        int lineStart = start == 0 ? 0 : text.LastIndexOf('\n', start - 1) + 1;
        if (lineStart < minStart)
        {
            return;
        }

        for (int i = lineStart; i < start; i++)
        {
            if (text[i] != ' ' && text[i] != '\t')
            {
                return;
            }
        }

        int j = end;
        while (j < text.Length && (text[j] == ' ' || text[j] == '\t'))
        {
            j++;
        }

        if (j == text.Length)
        {
            start = lineStart;
            end = j;
        }
        else if (text[j] == '\r' && j + 1 < text.Length && text[j + 1] == '\n')
        {
            start = lineStart;
            end = j + 2;
        }
        else if (text[j] == '\n')
        {
            start = lineStart;
            end = j + 1;
        }
    }
}
