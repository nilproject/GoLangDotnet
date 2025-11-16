using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class UnaryExprProcessor(ProcessorsRepository processors) : StatementProcessor
{
    //public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    //{
    //    if (treeNode.Children[0].FragmentName == "PrimaryExpr")
    //        return processors.PrimaryExprProcessor.Prepare(treeNode.Children[0], scope);
    //    else
    //    {
    //        switch (treeNode["unary_op"]!.Value)
    //        {
    //            case "<-":
    //            {
    //                if (scope.Function!.StateMachine is null)
    //                {
    //                    scope.Function.ReturnType = scope.Function.ReturnType == typeof(void)
    //                        ? typeof(ValueTask) 
    //                        : typeof(ValueTask<>).MakeGenericType(scope.Function.ReturnType);
    //                    scope.Function.StateMachine ??= new();
    //                    processors.Prepare(treeNode.Children[1], scope);
    //                    return true;
    //                }

    //                return processors.Prepare(treeNode.Children[1], scope);
    //            }

    //            default: throw new NotImplementedException();
    //        }
    //    }
    //}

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

                    var stateMachine = scope.Function!.StateMachine!;

                    result.AddRange(processors.BuildEmitNodes(treeNode.Children[1], scope));
                    var channelType = result[^1].ResultType;

                    if (channelType.GetGenericTypeDefinition() == typeof(Channel<>))
                    {
                        result.Add(new GetPropertyEmitNode(channelType.GetProperty(nameof(Channel<>.Reader))!));
                        channelType = result[^1].ResultType;
                    }
                    else if (channelType.GetGenericTypeDefinition() != typeof(ChannelReader<>))
                        throw new NotImplementedException();

                    result.Add(new GetPropertyEmitNode(typeof(CancellationToken).GetProperty(nameof(CancellationToken.None), BindingFlags.Static | BindingFlags.Public)!));
                    result.Add(new CallEmitNode(channelType.GetMethod(nameof(ChannelReader<>.ReadAsync))!));

                    result.Add(new SuspendPointEmitNode(result[^1], scope));

                    return result;
                }

                default: throw new NotImplementedException();
            }
        }
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
