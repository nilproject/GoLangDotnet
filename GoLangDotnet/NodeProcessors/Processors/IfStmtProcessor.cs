using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class IfStmtProcessor(ProcessorsRepository processors) : StatementProcessor
{
    //public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    //{
    //    var result = false;

    //    var sttmnt = treeNode["SimpleStmt"];
    //    if (sttmnt is not null)
    //        result |= processors.Prepare(sttmnt, scope);

    //    result |= processors.Prepare(treeNode["Expression"]!, scope);
    //    result |= processors.Prepare(treeNode["Block"]!, scope);

    //    var elseSttmnt = treeNode.Children[^1].FragmentName == "ElseStmt" ? treeNode.Children[^1] : null;
    //    if (elseSttmnt is not null)
    //        result |= processors.Prepare(treeNode["Else\\Block"] ?? treeNode["Else\\IfStmt"]!, scope);

    //    return result;
    //}

    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        var result = Enumerable.Empty<IEmitNode>();

        var sttmnt = treeNode["SimpleStmt"];
        if (sttmnt is not null)
            result = result.Concat(processors.BuildEmitNodes(sttmnt, scope));

        var elseSttmnt = treeNode.Children[^1].FragmentName == "ElseStmt" ? treeNode.Children[^1] : null;

        var exitLabel = new LabelEmitNode();
        var elseLabel = elseSttmnt is not null ? new LabelEmitNode() : exitLabel;

        var condition = processors.BuildEmitNodes(treeNode["Expression"]!, scope).ToArray();
        switch (condition[^1])
        {
            case SingleOpcodeEmitNode singleOpcode when singleOpcode.OpCode == OpCodes.Ceq:
            {
                condition[^1] = new SingleOpcodeEmitNode(OpCodes.Bne_Un, elseLabel);
                result = result.Concat(condition);
                break;
            }

            default:
                result = result
                    .Concat(condition)
                    .Concat([new SingleOpcodeEmitNode(OpCodes.Brfalse, elseLabel)]);
                break;
        }

        result = result.Concat(processors.BuildEmitNodes(treeNode["Block"]!, scope));

        if (elseSttmnt is not null)
        {
            result = result
                .Concat([new SingleOpcodeEmitNode(OpCodes.Br, exitLabel), elseLabel])
                .Concat(processors.BuildEmitNodes(treeNode["Else\\Block"] ?? treeNode["Else\\IfStmt"]!, scope));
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
