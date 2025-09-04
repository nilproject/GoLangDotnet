using GoLangDotnet.NodeCompilers.Statements;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Expressions;

internal class SimpleStmtBuilder : StatementBuilder
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        List<Dictionary<string, Variable>?> scopeStack,
        BuildersRepository builders,
        Type? expectedValueType)
    {
        return builders.Build(treeNode.Children[0], method, scopeStack, expectedValueType);
    }
}
