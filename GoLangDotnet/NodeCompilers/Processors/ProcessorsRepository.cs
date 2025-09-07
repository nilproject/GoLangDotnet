using GoLangDotnet.NodeCompilers.Statements;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Expressions;

internal sealed class ProcessorsRepository
{
    public readonly BlockProcessor BlockProcessor = new();
    public readonly SimpleStmtProcessor SimpleStmtProcessor = new();
    public readonly ExpressionProcessor ExpressionProcessor = new();
    public readonly PrimaryExprProcessor PrimaryExprProcessor = new();
    public readonly UnaryExprProcessor UnaryExprProcessor = new();
    public readonly LiteralProcessor LiteralProcessor = new();
    public readonly ReturnStmtProcessor ReturnStmtProcessor = new();

    public Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        ScopesManager entityResolver,
        Type? expectedValueType)
    {
        switch (treeNode.FragmentName)
        {
            case "Literal": return LiteralProcessor.Build(treeNode, method, entityResolver, this, expectedValueType);
            case "UnaryExpr": return UnaryExprProcessor.Build(treeNode, method, entityResolver, this, expectedValueType);
            case "PrimaryExpr": return PrimaryExprProcessor.Build(treeNode, method, entityResolver, this, expectedValueType);
            case "Expression": return ExpressionProcessor.Build(treeNode, method, entityResolver, this, expectedValueType);
            case "SimpleStmt": return SimpleStmtProcessor.Build(treeNode, method, entityResolver, this, expectedValueType);
            case "Block": return BlockProcessor.Build(treeNode, method, entityResolver, this, expectedValueType);
            case "ReturnStmt": return ReturnStmtProcessor.Build(treeNode, method, entityResolver, this, expectedValueType);
            case "StrictEqual": return null;
            default: throw new NotImplementedException();
        }
    }

    internal bool CheckReturnPresence(Parser.TreeNode treeNode)
    {
        switch (treeNode.FragmentName)
        {
            case "ReturnStmt": return true;

            case "Literal":
            case "UnaryExpr":
            case "PrimaryExpr":
            case "Expression":
            case "SimpleStmt":
            case "StrictEqual":
                return false;

            case "Block": return BlockProcessor.CheckReturnPresence(treeNode, this);

            default: throw new NotImplementedException();
        }
    }
}
