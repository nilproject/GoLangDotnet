using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class AssignmentProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method)
    {
        if (treeNode["assign_op"]!.Value != "=")
            throw new NotImplementedException();

        var targets = Utils.EnumerateExpressionList(treeNode["LeftExpression"]!).Select(x => processors.Build(x, method)).ToArray();
        var sources = Utils.EnumerateExpressionList(treeNode["RightExpression"]!).Select(x => processors.Build(x, method)).ToArray();

        if (targets.Length != sources.Length)
            throw new InvalidOperationException("Numbers of sources and targets are mismatch");

        var assignmentsStack = new Stack<IEmitNode>();

        var result = new List<IEmitNode>();

        for (var i = 0; i < targets.Length; i++)
        {
            var target = targets[i].ToArray();
            var source = sources[i];

            switch (target[^1])
            {
                case LoadVariableEmitNode loadVariableEmitNode when target.Length == 1:
                {
                    result.AddRange(source);
                    assignmentsStack.Push(new StoreVariableEmitNode(loadVariableEmitNode.Variable));
                    break;
                }

                default: throw new NotImplementedException();
            }
        }

        while (assignmentsStack.Count > 0)
            result.Add(assignmentsStack.Pop());

        return result;
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
