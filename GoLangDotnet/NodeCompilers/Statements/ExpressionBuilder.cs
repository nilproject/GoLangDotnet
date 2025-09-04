using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal class ExpressionBuilder : StatementBuilder
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        List<Dictionary<string, Variable>?> scopeStack,
        BuildersRepository builders, 
        Type? expectedValueType)
    {
        if (treeNode.Children[0].FragmentName is "UnaryExpr")
        {
            return builders.Build(treeNode.Children[0], method, scopeStack, expectedValueType);
        }
        else
        {
            throw new NotImplementedException();
        }
    }
}
