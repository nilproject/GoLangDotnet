using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class IncDecStmtProcessor(ProcessorsRepository processors) : StatementProcessor
{
    //public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    //{
    //    return processors.Prepare(treeNode.Children[0], scope);
    //}

    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        var expression = processors.BuildEmitNodes(treeNode.Children[0], scope).ToArray();
        var result = expression as IEnumerable<IEmitNode>;

        switch (expression[^1])
        {
            case LoadVariableEmitNode loadVar:
            {
                result = result.Concat([
                    new Constant(Convert.ChangeType(1, expression[^1].ResultType)),
                    new SingleOpcodeEmitNode(OpCodes.Add),
                    new StoreVariableEmitNode(loadVar.Variable),
                ]);
                break;
            }

            default: throw new NotImplementedException();
        }

        return result;
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
