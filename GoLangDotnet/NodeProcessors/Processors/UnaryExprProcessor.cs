using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class UnaryExprProcessor(ProcessorsRepository processors) : StatementProcessor
{
    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        if (treeNode.Children[0].FragmentName == "PrimaryExpr")
            return processors.PrimaryExprProcessor.BuildEmitNodes(treeNode.Children[0], scope);
        else
        {
            switch (treeNode["unary_op"]!.Value)
            {
                case "<-":
                {
                    var result = new List<IEmitNode>();

                    result.AddRange(processors.BuildEmitNodes(treeNode.Children[1], scope));                    
                    EmitHelpers.AddChannelReading(scope, result);
                    return result;
                }

                default: throw new NotImplementedException();
            }
        }
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
