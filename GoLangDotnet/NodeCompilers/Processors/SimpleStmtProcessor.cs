using GoLangDotnet.NodeCompilers.Statements;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Expressions;

internal class SimpleStmtProcessor : StatementProcessor
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        ScopesManager entityResolver,
        ProcessorsRepository builders,
        Type? expectedValueType)
    {
        return builders.Build(treeNode.Children[0], method, entityResolver, expectedValueType);
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
