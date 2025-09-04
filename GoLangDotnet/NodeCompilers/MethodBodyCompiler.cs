using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers;

internal class MethodBodyCompiler
{
    private readonly BuildersRepository _builders = new();

    public void Build(Parser.TreeNode treeNode, FunctionContext method)
    {
        var scopeStack = new List<Dictionary<string, Variable>?>{null};
        
        _builders.Build(treeNode, method, scopeStack, null);

        scopeStack.RemoveAt(scopeStack.Count - 1);
    }
}
