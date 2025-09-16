using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class IncDecStmtProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method)
    {
        var expression = processors.Build(treeNode.Children[0], method).ToArray();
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
