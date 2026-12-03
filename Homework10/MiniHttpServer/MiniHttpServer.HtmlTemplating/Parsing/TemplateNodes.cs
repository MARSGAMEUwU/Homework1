namespace MiniHttpServer.HtmlTemplating.Parsing;

/// <summary>Узел синтаксического дерева шаблона.</summary>
internal abstract class TemplateNode
{
}

internal sealed class TextNode : TemplateNode
{
    public TextNode(string text) => Text = text;

    public string Text { get; }
}

internal sealed class VariableNode : TemplateNode
{
    public VariableNode(string path, int line)
    {
        Path = path;
        Line = line;
    }

    public string Path { get; }

    public int Line { get; }
}

internal sealed class IfNode : TemplateNode
{
    public IfNode(string path, bool negate, int line)
    {
        Path = path;
        Negate = negate;
        Line = line;
    }

    public string Path { get; }

    public bool Negate { get; }

    public int Line { get; }

    public List<TemplateNode> Then { get; } = new();

    public List<TemplateNode> Else { get; } = new();
}

internal sealed class ForEachNode : TemplateNode
{
    public ForEachNode(string variableName, string collectionPath, int line)
    {
        VariableName = variableName;
        CollectionPath = collectionPath;
        Line = line;
    }

    public string VariableName { get; }

    public string CollectionPath { get; }

    public int Line { get; }

    public List<TemplateNode> Body { get; } = new();
}
