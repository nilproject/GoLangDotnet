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
        ProcessorsRepository builders,
        Type? expectedValueType)
    {
        using (scopesManager.NewScope())
            foreach (var statement in treeNode.Enumerate("[Statement]"))
            {
                var lastType = builders.Build(statement.Children[0], method, scopesManager, null);
                if (lastType != null && lastType != typeof(void))
                    (method.ClrMethodInfo as MethodBuilder)!.GetILGenerator().Emit(OpCodes.Pop);
            }

        return null;
    }
}
