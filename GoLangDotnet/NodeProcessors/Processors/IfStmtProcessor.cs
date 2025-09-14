using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class IfStmtProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method)
    {
        var sttmnt = treeNode["SimpleStmt"];
        if (sttmnt is not null)
            processors.Build(sttmnt, method);

        var elseSttmnt = treeNode.Children[^1].FragmentName == "ElseStmt" ? treeNode.Children[^1] : null;

        //var generator = (method.ClrMethodInfo as MethodBuilder)!.GetILGenerator();
        //var exitLabel = generator.DefineLabel();
        //var elseLabel = elseSttmnt is not null ? generator.DefineLabel() : exitLabel;

        processors.Build(treeNode["Expression"]!, method);

        //generator.Emit(OpCodes.Brfalse_S, elseLabel);

        processors.Build(treeNode["Block"]!, method);

        if (elseSttmnt is not null)
        {
            //generator.Emit(OpCodes.Jmp, exitLabel);
            //generator.MarkLabel(elseLabel);

            processors.Build(treeNode["Else\\Block"]!, method);
        }

        //generator.MarkLabel(exitLabel);

        return null;
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors)
    {
        if (treeNode.Children[^1].FragmentName != "ElseStmt")
            return false;

        return processors.CheckReturnPresence(treeNode.Children[^2])
            && processors.CheckReturnPresence(treeNode.Children[^1].Children[^1]);
    }
}
