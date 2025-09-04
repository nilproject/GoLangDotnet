using GoLangDotnet.NodeCompilers.Statements;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Expressions;

internal sealed class BuildersRepository
{
    public readonly BlockBuilder BlockBuilder = new();
    public readonly SimpleStmtBuilder SimpleStmtBuilder = new();
    public readonly ExpressionBuilder ExpressionBuilder = new();
    public readonly PrimaryExprBuilder PrimaryExprBuilder = new();
    public readonly UnaryExprBuilder UnaryExprBuilder = new();
    public readonly LiteralBuilder LiteralBuilder = new();

    public Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        List<Dictionary<string, Variable>?> scopeStack,
        Type? expectedValueType)
    {
        switch (treeNode.FragmentName)
        {
            case "Literal": return LiteralBuilder.Build(treeNode, method, scopeStack, this, expectedValueType); break;
            case "UnaryExpr": return UnaryExprBuilder.Build(treeNode, method, scopeStack, this, expectedValueType); break;
            case "PrimaryExpr": return PrimaryExprBuilder.Build(treeNode, method, scopeStack, this, expectedValueType); break;
            case "Expression": return ExpressionBuilder.Build(treeNode, method, scopeStack, this, expectedValueType); break;
            case "SimpleStmt": return SimpleStmtBuilder.Build(treeNode, method, scopeStack, this, expectedValueType); break;
            case "Block": return BlockBuilder.Build(treeNode, method, scopeStack, this, expectedValueType); break;
            default: throw new NotImplementedException();
        }
    }
}
