using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal abstract class StatementProcessor
{
    public abstract IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope);

    public abstract bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors);

    //public abstract bool Prepare(Parser.TreeNode treeNode, Scope scope);
}
