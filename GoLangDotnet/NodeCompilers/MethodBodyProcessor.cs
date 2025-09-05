using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers;

internal class MethodBodyProcessor
{
    private readonly ProcessorsRepository _processors = new();

    public void Build(Parser.TreeNode treeNode, ScopesManager entityResolver, FunctionContext method)
    {
        using (entityResolver.NewScope())
            _processors.Build(treeNode, method, entityResolver, null);
    }
}
