using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class ReturnStmtProcessor(ProcessorsRepository processors) : StatementProcessor
{
    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        var returnParametersInfo = scope.Function!.Ast!["Signature\\Result\\Parameters"] is { } prmsAst
            ? Utils.EnumerateParametersList(prmsAst, scope).ToArray()
            : [new ParameterItem("", scope.Function.ReturnType, false)];

        if (treeNode.Children[1].FragmentName == "ExpressionList")
        {
            var list = Utils.EnumerateExpressionList(treeNode.Children[1]).ToArray();

            if (list.Length != returnParametersInfo.Length)
                throw new InvalidOperationException("Incorrect number of result values");

            yield return new Deferred(
                () => scope.Function.StateMachine is null ? null : new LoadVariableEmitNode(scope.Function.ClosureVariable!));

            foreach (var expression in list)
            {
                foreach (var node in processors.BuildEmitNodes(expression, scope))
                    yield return node;
            }

            if (returnParametersInfo.Length > 1)
            {
                var tupleConstructor = scope.Function.ReturnType.GetConstructors()[0];
                yield return new CallEmitNode(tupleConstructor);

                if (scope.Function.ReturnType.IsValueType)
                    yield return new ReLoadValueEmitNode(scope.Function.ReturnType, false);
            }

            yield return new Deferred(
                () => scope.Function.StateMachine is null ? null : new SetFieldEmitNode(scope.Function.StateMachine!.ResultField!));
        }
        else
        {
            foreach (var returnPrmInfo in returnParametersInfo)
            {
                var returnVar = scope.ResolveEntity(returnPrmInfo.Name!);
                if (returnVar is not Variable v)
                    throw new InvalidOperationException("Undefined variable \"" + returnPrmInfo.Name + "\"");

                yield return new LoadVariableEmitNode(v);
            }
        }

        yield return new ReturnEmitNode(scope);
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => true;
}
