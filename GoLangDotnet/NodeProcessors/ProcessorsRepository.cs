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
    public readonly SendStmtProcessor SendStmtProcessor;

#pragma warning disable CS8618
    public ProcessorsRepository()
#pragma warning restore CS8618
    {
        object[] prms = [this];
        foreach (var field in typeof(ProcessorsRepository).GetFields())
            field.SetValue(this, Activator.CreateInstance(field.FieldType, prms));
    }

    public IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        return treeNode.FragmentName switch
        {
            "GoStmt" => GoStmtProcessor.BuildEmitNodes(treeNode, scope),
            "Literal" => LiteralProcessor.BuildEmitNodes(treeNode, scope),
            "UnaryExpr" => UnaryExprProcessor.BuildEmitNodes(treeNode, scope),
            "PrimaryExpr" => PrimaryExprProcessor.BuildEmitNodes(treeNode, scope),
            "Expression" => ExpressionProcessor.BuildEmitNodes(treeNode, scope),
            "SimpleStmt" => SimpleStmtProcessor.BuildEmitNodes(treeNode, scope),
            "Block" => BlockProcessor.BuildEmitNodes(treeNode, scope),
            "ReturnStmt" => ReturnStmtProcessor.BuildEmitNodes(treeNode, scope),
            "IfStmt" => IfStmtProcessor.BuildEmitNodes(treeNode, scope),
            "Assignment" => AssignmentProcessor.BuildEmitNodes(treeNode, scope),
            "ForStmt" => ForStmtProcessor.BuildEmitNodes(treeNode, scope),
            "Declaration" or "ShortVarDecl" => ShortVarDeclProcessor.BuildEmitNodes(treeNode, scope),
            "IncDecStmt" => IncDecStmtProcessor.BuildEmitNodes(treeNode, scope),
            "StrictEqual" => [],
            "SendStmt" => SendStmtProcessor.BuildEmitNodes(treeNode, scope),
            _ => throw new NotImplementedException(),
        };
    }

    public bool CheckReturnPresence(Parser.TreeNode treeNode)
    {
        return treeNode.FragmentName switch
        {
            "ReturnStmt" => true,
            "GoStmt" or 
            "Literal" or 
            "UnaryExpr" or 
            "PrimaryExpr" or 
            "Expression" or 
            "SimpleStmt" or
            "SendStmt" or
            "StrictEqual" => false,
            "Block" => BlockProcessor.CheckReturnPresence(treeNode, this),
            "IfStmt" => IfStmtProcessor.CheckReturnPresence(treeNode, this),
            _ => throw new NotImplementedException(),
        };
    }
}
