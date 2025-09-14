using System.Reflection.Emit;
using System.Xml.Linq;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class BlockProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method)
    {
        using (scopesManager.NewScope())
            for (int i = 1; i < treeNode.Children.Count - 1; i++)
            {
                var statement = treeNode.Children[i];
                var lastEmitNode = null as IEmitNode;
                foreach (var node in processors.Build(statement.Children[0], method))
                    yield return lastEmitNode = node;

                if (lastEmitNode is not null && lastEmitNode?.ResultType != typeof(void))
                    yield return new SingleOpcodeEmitNode(OpCodes.Pop);
            }
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors)
    {
        for (int i = treeNode.Children.Count - 1; i-- > 1;)
        {
            var statement = treeNode.Children[i];
            if (statement.Children[0].FragmentName == "ReturnStmt")
                return true;

            if (processors.CheckReturnPresence(statement.Children[0]))
                return true;
        }

        return false;
    }
}
