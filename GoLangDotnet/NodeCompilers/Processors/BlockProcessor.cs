using System.Reflection.Emit;
using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal class BlockProcessor : StatementProcessor
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        ScopesManager scopesManager,
        ProcessorsRepository processors,
        Type? expectedValueType)
    {
        using (scopesManager.NewScope())
            for (int i = 1; i < treeNode.Children.Count - 1; i++)
            {
                var statement = treeNode.Children[i];
                var lastType = processors.Build(statement.Children[0], method, scopesManager, null);
                if (lastType != null && lastType != typeof(void))
                    (method.ClrMethodInfo as MethodBuilder)!.GetILGenerator().Emit(OpCodes.Pop);
            }

        return null;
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
