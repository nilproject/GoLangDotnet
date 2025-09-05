using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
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
}
