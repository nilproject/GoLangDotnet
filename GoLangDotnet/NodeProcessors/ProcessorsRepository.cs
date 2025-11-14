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
    public ProcessorsRepository()
#pragma warning restore CS8618
    {
        object[] prms = [this];
        foreach(var field in typeof(ProcessorsRepository).GetFields())
            field.SetValue(this, Activator.CreateInstance(field.FieldType, prms));
    }

    public IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, Scope scope)
    {
        switch (treeNode.FragmentName)
        {
            case "GoStmt": return GoStmtProcessor.Build(treeNode, scope);
            case "Literal": return LiteralProcessor.Build(treeNode, scope);
            case "UnaryExpr": return UnaryExprProcessor.Build(treeNode, scope);
            case "PrimaryExpr": return PrimaryExprProcessor.Build(treeNode, scope);
            case "Expression": return ExpressionProcessor.Build(treeNode, scope);
            case "SimpleStmt": return SimpleStmtProcessor.Build(treeNode, scope);
            case "Block": return BlockProcessor.Build(treeNode, scope);
            case "ReturnStmt": return ReturnStmtProcessor.Build(treeNode, scope);
            case "IfStmt": return IfStmtProcessor.Build(treeNode, scope);
            case "Assignment": return AssignmentProcessor.Build(treeNode, scope);
            case "ForStmt": return ForStmtProcessor.Build(treeNode, scope);
            case "Declaration":
            case "ShortVarDecl": return ShortVarDeclProcessor.Build(treeNode, scope);
            case "IncDecStmt": return IncDecStmtProcessor.Build(treeNode, scope);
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
