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
    public readonly ForStmtProcessor ForStmtProcessor;
    public readonly DeclarationProcessor ShortVarDeclProcessor;
    public readonly IncDecStmtProcessor IncDecStmtProcessor;
    public readonly GoStmtProcessor GoStmtProcessor;

#pragma warning disable CS8618
    public ProcessorsRepository(ScopesManager scopesManager)
#pragma warning restore CS8618
    {
        object[] prms = [this, scopesManager];
        foreach(var field in typeof(ProcessorsRepository).GetFields())
            field.SetValue(this, Activator.CreateInstance(field.FieldType, prms));
    }

    public IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext function)
    {
        switch (treeNode.FragmentName)
        {
            case "GoStmt": return GoStmtProcessor.Build(treeNode, function);
            case "Literal": return LiteralProcessor.Build(treeNode, function);
            case "UnaryExpr": return UnaryExprProcessor.Build(treeNode, function);
            case "PrimaryExpr": return PrimaryExprProcessor.Build(treeNode, function);
            case "Expression": return ExpressionProcessor.Build(treeNode, function);
            case "SimpleStmt": return SimpleStmtProcessor.Build(treeNode, function);
            case "Block": return BlockProcessor.Build(treeNode, function);
            case "ReturnStmt": return ReturnStmtProcessor.Build(treeNode, function);
            case "IfStmt": return IfStmtProcessor.Build(treeNode, function);
            case "Assignment": return AssignmentProcessor.Build(treeNode, function);
            case "ForStmt": return ForStmtProcessor.Build(treeNode, function);
            case "Declaration":
            case "ShortVarDecl": return ShortVarDeclProcessor.Build(treeNode, function);
            case "IncDecStmt": return IncDecStmtProcessor.Build(treeNode, function);
            case "StrictEqual": return [];
            default: throw new NotImplementedException();
        }
    }

    internal bool CheckReturnPresence(Parser.TreeNode treeNode)
    {
        switch (treeNode.FragmentName)
        {
            case "ReturnStmt": return true;

            case "GoStmt":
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
