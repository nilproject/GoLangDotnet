using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal abstract class StatementBuilder
{
    public abstract Type? Build(
        Parser.TreeNode treeNode, 
        FunctionContext method, 
        List<Dictionary<string, Variable>?> scopeStack,
        BuildersRepository builders,
        Type? expectedValueType);
}
