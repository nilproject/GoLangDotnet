using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal class UnaryExprProcessor : StatementProcessor
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        ScopesManager entityResolver,
        ProcessorsRepository builders,
        Type? expectedValueType)
    {
        if (treeNode.Children[0].FragmentName == "PrimaryExpr")
            return builders.PrimaryExprProcessor.Build(treeNode.Children[0], method, entityResolver, builders, expectedValueType);
        else
            throw new NotImplementedException();
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
