using System.Reflection.Emit;
using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal class BlockBuilder : StatementBuilder
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        List<Dictionary<string, Variable>?> scopeStack,
        BuildersRepository builders,
        Type? expectedValueType)
    {
        scopeStack.Add(null);

        foreach (var statement in treeNode.Enumerate("[Statement]"))
        {
            var lastType = builders.Build(statement.Children[0], method, scopeStack, null);
            if (lastType != null && lastType != typeof(void))
                (method.ClrMethodInfo as MethodBuilder)!.GetILGenerator().Emit(OpCodes.Pop);
        }

        scopeStack.RemoveAt(scopeStack.Count - 1);
        return null;
    }
}
