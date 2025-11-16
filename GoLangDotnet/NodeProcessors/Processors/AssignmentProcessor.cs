using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class AssignmentProcessor(ProcessorsRepository processors) : StatementProcessor
{
    //public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    //{
    //    return Utils.EnumerateExpressionList(treeNode["LeftExpression"]!)
    //        .Concat(Utils.EnumerateExpressionList(treeNode["RightExpression"]!))
    //        .Aggregate(false, (x, y) => x | processors.Prepare(y, scope));
    //}

    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        if (treeNode["assign_op"]!.Value != "=")
            throw new NotImplementedException();

        var targets = Utils.EnumerateExpressionList(treeNode["LeftExpression"]!).Select(x => processors.BuildEmitNodes(x, scope)).ToArray();
        var sources = Utils.EnumerateExpressionList(treeNode["RightExpression"]!).Select(x => processors.BuildEmitNodes(x, scope)).ToArray();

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
