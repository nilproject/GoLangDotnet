using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class SimpleStmtProcessor(ProcessorsRepository processors) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, Scope scope) 
        => processors.Build(treeNode.Children[0], scope);

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
