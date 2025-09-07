using System.Diagnostics;
using System.Reflection.Emit;
using GoLangDotnet.NodeCompilers.Expressions;
using GoLangDotnet.NodeCompilers.Statements;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers;

internal class ReturnStmtProcessor : StatementProcessor
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        ScopesManager entityResolver,
        ProcessorsRepository builders,
        Type? expectedValueType)
    {
        if (treeNode.Children[1].FragmentName == "ExpressionList")
        {
            var list = Utils.EnumerateExpressionList(treeNode.Children[1]);
            foreach (var expression in list)
            {
                var valueType = builders.Build(expression, method, entityResolver, method.ClrMethodInfo!.ReturnType);

                Debug.Assert(valueType == method.ClrMethodInfo.ReturnType, "not implemented yet");
            }
        }

        (method.ClrMethodInfo as MethodBuilder)!.GetILGenerator().Emit(OpCodes.Ret);
        return null;
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => true;
}
