using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal abstract class StatementProcessor
{
    public abstract IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method);

    public abstract bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors);
}
