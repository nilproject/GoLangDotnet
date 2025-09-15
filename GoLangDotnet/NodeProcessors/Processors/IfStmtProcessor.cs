using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class IfStmtProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method)
    {
        var result = Enumerable.Empty<IEmitNode>();

        var sttmnt = treeNode["SimpleStmt"];
        if (sttmnt is not null)
            result = result.Concat(processors.Build(sttmnt, method));

        var elseSttmnt = treeNode.Children[^1].FragmentName == "ElseStmt" ? treeNode.Children[^1] : null;

        var exitLabel = new LabelEmitNode();
        var elseLabel = elseSttmnt is not null ? new LabelEmitNode() : exitLabel;

        var condition = processors.Build(treeNode["Expression"]!, method).ToArray();
        switch (condition[^1])
        {
            case SingleOpcodeEmitNode singleOpcode when singleOpcode.OpCode == OpCodes.Ceq:
            {
                condition[^1] = new SingleOpcodeEmitNode(OpCodes.Bne_Un_S, elseLabel);
                result = result.Concat(condition);
                break;
            }

            default:
                result = result
                    .Concat(condition)
                    .Concat([new SingleOpcodeEmitNode(OpCodes.Brfalse_S, elseLabel)]);
                break;
        }

        result = result.Concat(processors.Build(treeNode["Block"]!, method));

        if (elseSttmnt is not null)
        {
            result = result
                .Concat([new SingleOpcodeEmitNode(OpCodes.Br, exitLabel), elseLabel])
                .Concat(processors.Build(treeNode["Else\\Block"] ?? treeNode["Else\\IfStmt"]!, method));
        }

        result = result.Concat([exitLabel]);

#if DEBUG
        var temp = result.ToArray();
        return temp;
#else
        return result;
#endif
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors)
    {
        if (treeNode.Children[^1].FragmentName != "ElseStmt")
            return false;

        return processors.CheckReturnPresence(treeNode.Children[^2])
            && processors.CheckReturnPresence(treeNode.Children[^1].Children[^1]);
    }
}
