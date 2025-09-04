using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal class UnaryExprBuilder : StatementBuilder
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        List<Dictionary<string, Variable>?> scopeStack,
        BuildersRepository builders,
        Type? expectedValueType)
    {
        if (treeNode.Children[0].FragmentName == "PrimaryExpr")
            return builders.PrimaryExprBuilder.Build(treeNode.Children[0], method, scopeStack, builders, expectedValueType);
        else
            throw new NotImplementedException();
    }
}
