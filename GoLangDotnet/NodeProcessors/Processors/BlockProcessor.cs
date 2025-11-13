using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class BlockProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext function)
    {
        var result = new List<IEmitNode>();

        using (scopesManager.NewScope())
        using (LexicalScopeEmitNode.Scope(scopesManager.Scope, function, result))
        {
            for (int i = 1; i < treeNode.Children.Length - 1; i++)
            {
                var statement = treeNode.Children[i];
                var lastEmitNode = null as IEmitNode;
                foreach (var node in processors.Build(statement.Children[0], function))
                    result.Add(lastEmitNode = node);

                if (lastEmitNode is not null && lastEmitNode?.ResultType != typeof(void))
                    result.Add(new SingleOpcodeEmitNode(OpCodes.Pop));
            }
        }

        return result;
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors)
    {
        for (int i = treeNode.Children.Length - 1; i-- > 1;)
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
