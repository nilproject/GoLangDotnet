using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class UnaryExprProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext function)
    {
        if (treeNode.Children[0].FragmentName == "PrimaryExpr")
            return processors.PrimaryExprProcessor.Build(treeNode.Children[0], function);
        else
        {
            switch (treeNode["unary_op"]!.Value)
            {
                case "<-":
                {
                    var result = new List<IEmitNode>();
                    var stateMachine = function.StateMachine ??= new(function);

                    result.Add(new LoadVariableEmitNode(stateMachine.State));

                    result.AddRange(processors.Build(treeNode.Children[1], function));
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

                    var tempVar = stateMachine.TempVariables.FirstOrDefault(x => x.Type == result[^1].ResultType);
                    if (tempVar is null)
                    {
                        tempVar = new Variable("<>temp" + stateMachine.TempVariables.Count, result[^1].ResultType, function);
                        stateMachine.TempVariables.Add(tempVar);
                    }

                    result.Add(new StoreVariableEmitNode(tempVar));

                    result.Add(new LoadVariableEmitNode(stateMachine.State));
                    result.Add(new LoadVariableEmitNode(tempVar, true));

                    result.Add(new CallEmitNode(tempVar.Type.GetMethod(nameof(ValueTask<>.GetAwaiter))!));
                    result.Add(new ReLoadValueEmitNode(result[^1].ResultType, true));
                    result.Add(new LoadVariableEmitNode(stateMachine.State));
                    result.Add(new LoadVariableEmitNode(stateMachine.ContinueAction));
                    result.Add(new CallEmitNode(result[^3].ResultType.GetMethod(nameof(ValueTaskAwaiter.OnCompleted))!));

                    var resumeLabel = new StateLabelEmitNode();

                    result.Add(new LoadVariableEmitNode(stateMachine.State));
                    result.Add(new Constant(new Lazy<int>(() => resumeLabel.Id!.Value)));
                    result.Add(new StoreVariableEmitNode(stateMachine.StateIndex));

                    result.Add(new SingleOpcodeEmitNode(OpCodes.Br, stateMachine.SuspendLabel));

                    stateMachine.ResumeLabels.Add(resumeLabel);
                    result.Add(resumeLabel);
                    //result.Add(new SingleOpcodeEmitNode(OpCodes.Pop));

                    result.Add(new LoadVariableEmitNode(stateMachine.State));
                    result.Add(new LoadVariableEmitNode(tempVar, true));
                    result.Add(new GetPropertyEmitNode(tempVar.Type.GetProperty(nameof(ValueTask<>.Result))!));

                    return result;
                }

                default: throw new NotImplementedException();
            }
        }
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
