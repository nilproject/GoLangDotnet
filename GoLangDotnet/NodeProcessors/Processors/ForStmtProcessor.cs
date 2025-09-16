using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class ForStmtProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method)
    {
        var result = new List<IEmitNode>();

        var exitLabel = new LabelEmitNode();
        var repeatLabel = new LabelEmitNode();

        switch (treeNode.Children[1].Name)
        {
            case "ForClause":
            {
                var forClause = treeNode.Children[1];
                
                var init = forClause["InitStmt"];
                if (init is not null)
                    result.AddRange(processors.Build(init, method));

                result.Add(repeatLabel);

                var condition = forClause["Condition"];
                if (condition is not null)
                    addCondition(method, result, exitLabel, condition);

                result.AddRange(processors.Build(treeNode["Block"]!, method));

                var post = forClause["PostStmt"];
                if (post is not null)
                    result.AddRange(processors.Build(post, method));

                result.Add(new SingleOpcodeEmitNode(OpCodes.Br, repeatLabel));
                result.Add(exitLabel);

                break;
            }

            case "Condition":
            {
                result.Add(repeatLabel);

                addCondition(method, result, exitLabel, treeNode["Condition"]!);

                result.AddRange(processors.Build(treeNode["Block"]!, method));

                result.Add(new SingleOpcodeEmitNode(OpCodes.Br, repeatLabel));
                result.Add(exitLabel);

                break;
            }

            case "RangeClause":
            {
                // TODO: Enumerators
                throw new NotImplementedException();
            }

            default: throw new NotImplementedException();
        }

        return result;
    }

    private void addCondition(FunctionContext method, List<IEmitNode> result, LabelEmitNode exitLabel, Parser.TreeNode condition)
    {
        result.AddRange(processors.Build(condition, method));
        if (result[^1] is SingleOpcodeEmitNode singleOpcode)
        {
            var alterOpcode = EmitHelpers.AlternateComapreOpcodeToBranchOpcode(singleOpcode.OpCode);
            if (alterOpcode.HasValue)
                result[^1] = new SingleOpcodeEmitNode(alterOpcode.Value, exitLabel);
            else
                result.Add(new SingleOpcodeEmitNode(OpCodes.Brfalse_S, exitLabel));
        }
        else
            result.Add(new SingleOpcodeEmitNode(OpCodes.Brfalse_S, exitLabel));
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors)
    {
        if (treeNode.Children[^1].FragmentName != "ElseStmt")
            return false;

        return processors.CheckReturnPresence(treeNode.Children[^2])
            && processors.CheckReturnPresence(treeNode.Children[^1].Children[^1]);
    }
}
