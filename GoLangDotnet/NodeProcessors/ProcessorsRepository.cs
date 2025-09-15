using GoLangDotnet.Emitting;
using GoLangDotnet.NodeProcessors.Processors;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors;

internal sealed class ProcessorsRepository
{
    public readonly BlockProcessor BlockProcessor;
    public readonly SimpleStmtProcessor SimpleStmtProcessor;
    public readonly ExpressionProcessor ExpressionProcessor;
    public readonly PrimaryExprProcessor PrimaryExprProcessor;
    public readonly UnaryExprProcessor UnaryExprProcessor;
    public readonly LiteralProcessor LiteralProcessor;
    public readonly ReturnStmtProcessor ReturnStmtProcessor;
    public readonly IfStmtProcessor IfStmtProcessor;
    public readonly AssignmentProcessor AssignmentProcessor;

    public ProcessorsRepository(ScopesManager scopesManager)
    {
        BlockProcessor = new(this, scopesManager);
        SimpleStmtProcessor = new(this, scopesManager);
        ExpressionProcessor = new(this, scopesManager);
        PrimaryExprProcessor = new(this, scopesManager);
        UnaryExprProcessor = new(this, scopesManager);
        LiteralProcessor = new(this, scopesManager);
        ReturnStmtProcessor = new(this, scopesManager);
        IfStmtProcessor = new(this, scopesManager);
        AssignmentProcessor = new(this, scopesManager);
    }

    public IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext function)
    {
        switch (treeNode.FragmentName)
        {
            case "Literal": return LiteralProcessor.Build(treeNode, function);
            case "UnaryExpr": return UnaryExprProcessor.Build(treeNode, function);
            case "PrimaryExpr": return PrimaryExprProcessor.Build(treeNode, function);
            case "Expression": return ExpressionProcessor.Build(treeNode, function);
            case "SimpleStmt": return SimpleStmtProcessor.Build(treeNode, function);
            case "Block": return BlockProcessor.Build(treeNode, function);
            case "ReturnStmt": return ReturnStmtProcessor.Build(treeNode, function);
            case "IfStmt": return IfStmtProcessor.Build(treeNode, function);
            case "Assignment": return AssignmentProcessor.Build(treeNode, function);
            case "StrictEqual": return [];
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
            case "IfStmt": return IfStmtProcessor.CheckReturnPresence(treeNode, this);

            default: throw new NotImplementedException();
        }
    }
}
