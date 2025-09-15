using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class ReturnStmtProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext function)
    {
        var returnParametersInfo = function.Ast!["Signature\\Result\\Parameters"] is { } prmsAst
            ? Utils.EnumerateParametersList(prmsAst, scopesManager).ToArray()
            : [new ParameterListItem("", function.ClrMethodInfo!.ReturnType, false)];

        if (treeNode.Children[1].FragmentName == "ExpressionList")
        {
            var list = Utils.EnumerateExpressionList(treeNode.Children[1]).ToArray();

            if (list.Length != returnParametersInfo.Length)
                throw new InvalidOperationException("Incorrect number of result values");

            foreach (var expression in list)
            {
                foreach (var node in processors.Build(expression, function))
                    yield return node;
            }

            if (returnParametersInfo.Length > 1)
            {
                var tupleConstructor = function.ClrMethodInfo!.ReturnType.GetConstructors()[0];
                yield return new CallEmitNode(tupleConstructor);

                var returnVar = (Variable?)scopesManager.ResolveEntity("<temp_ret>");
                yield return new StoreVariableEmitNode(returnVar ?? throw new InvalidOperationException("<temp_ret> is not defined"));
                yield return new LoadVariableEmitNode(returnVar);
            }
        }
        else
        {
            foreach (var returnPrmInfo in returnParametersInfo)
            {
                var returnVar = scopesManager.ResolveEntity(returnPrmInfo.Name);
                if (returnVar is not Variable v)
                    throw new InvalidOperationException("Undefined variable \"" + returnPrmInfo.Name + "\"");

                yield return new LoadVariableEmitNode(v);
            }
        }

        yield return new SingleOpcodeEmitNode(OpCodes.Ret);
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => true;
}
