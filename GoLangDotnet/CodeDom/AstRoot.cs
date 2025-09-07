namespace GoLangDotnet.CodeDom;

public class AstRoot
{
    public IList<CodeNode> Children { get; } = new List<CodeNode>();

    public Package? Package { get; private set; }
}
