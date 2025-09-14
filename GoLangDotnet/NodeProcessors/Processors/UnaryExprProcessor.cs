using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class UnaryExprProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method)
    {
        if (treeNode.Children[0].FragmentName == "PrimaryExpr")
            return processors.PrimaryExprProcessor.Build(treeNode.Children[0], method);
        else
            throw new NotImplementedException();
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
