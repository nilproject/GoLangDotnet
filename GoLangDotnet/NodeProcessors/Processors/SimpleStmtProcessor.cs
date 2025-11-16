using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class SimpleStmtProcessor(ProcessorsRepository processors) : StatementProcessor
{
    //public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    //    => processors.Prepare(treeNode.Children[0], scope);

    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
        => processors.BuildEmitNodes(treeNode.Children[0], scope);

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
