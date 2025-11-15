using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class BlockProcessor(ProcessorsRepository processors) : StatementProcessor
{
    public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    {
        var result = false;
        scope = new Scope(scope);

        for (int i = 1; i < treeNode.Children.Length - 1; i++)
        {
            var statement = treeNode.Children[i];
            var lastEmitNode = null as IEmitNode;
            result |= processors.Prepare(statement.Children[0], scope);
        }

        return result;
    }

    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, Scope scope)
    {
        var result = new List<IEmitNode>();

        scope = new Scope(scope);

        using (LexicalScopeEmitNode.Scope(scope, result))
        {
            for (int i = 1; i < treeNode.Children.Length - 1; i++)
            {
                var statement = treeNode.Children[i];
                var lastEmitNode = null as IEmitNode;
                foreach (var node in processors.Build(statement.Children[0], scope))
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
