using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class UnaryExprProcessor(ProcessorsRepository processors) : StatementProcessor
{
    public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    {
        if (treeNode.Children[0].FragmentName == "PrimaryExpr")
            return processors.PrimaryExprProcessor.Prepare(treeNode.Children[0], scope);
        else
        {
            switch (treeNode["unary_op"]!.Value)
            {
                case "<-":
                {
                    if (scope.Function!.StateMachine is null)
                    {
                        scope.Function.ReturnType = scope.Function.ReturnType == typeof(void)
                            ? typeof(ValueTask) 
                            : typeof(ValueTask<>).MakeGenericType(scope.Function.ReturnType);
                        scope.Function.StateMachine ??= new();
                        processors.Prepare(treeNode.Children[1], scope);
                        return true;
                    }

                    return processors.Prepare(treeNode.Children[1], scope);
                }

                default: throw new NotImplementedException();
            }
        }
    }

    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, Scope scope)
    {
        if (treeNode.Children[0].FragmentName == "PrimaryExpr")
            return processors.PrimaryExprProcessor.Build(treeNode.Children[0], scope);
        else
        {
            switch (treeNode["unary_op"]!.Value)
            {
                case "<-":
                {
                    var result = new List<IEmitNode>();

                    var stateMachine = scope.Function!.StateMachine!;

                    result.Add(new LoadVariableEmitNode(scope.Function.ExternScopeVariable!));

                    result.AddRange(processors.Build(treeNode.Children[1], scope));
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
                        tempVar = new Field("<>temp" + stateMachine.TempVariables.Count, result[^1].ResultType);
                        stateMachine.TempVariables.Add(tempVar);
                    }

                    result.Add(new SetFieldEmitNode(tempVar));

                    result.Add(new LoadVariableEmitNode(scope.Function.ExternScopeVariable!));
                    result.Add(new GetFieldEmitNode(tempVar, true));

                    result.Add(new CallEmitNode(tempVar.Type.GetMethod(nameof(ValueTask<>.GetAwaiter))!));
                    result.Add(new ReLoadValueEmitNode(result[^1].ResultType, true));
                    result.Add(new LoadVariableEmitNode(scope.Function.ExternScopeVariable!));
                    result.Add(new GetFieldEmitNode(stateMachine.ContinueAction));
                    result.Add(new CallEmitNode(result[^3].ResultType.GetMethod(nameof(ValueTaskAwaiter.OnCompleted))!));

                    var resumeLabel = new StateLabelEmitNode();

                    result.Add(new LoadVariableEmitNode(scope.Function.ExternScopeVariable!));
                    result.Add(new Constant(new Lazy<int>(() => resumeLabel.Id!.Value)));
                    result.Add(new SetFieldEmitNode(stateMachine.StateIndex));

                    result.Add(new SingleOpcodeEmitNode(OpCodes.Br, stateMachine.SuspendLabel));

                    stateMachine.ResumeLabels.Add(resumeLabel);
                    result.Add(resumeLabel);
                    //result.Add(new SingleOpcodeEmitNode(OpCodes.Pop));

                    result.Add(new LoadVariableEmitNode(scope.Function.ExternScopeVariable!));
                    result.Add(new GetFieldEmitNode(tempVar, true));
                    result.Add(new GetPropertyEmitNode(tempVar.Type.GetProperty(nameof(ValueTask<>.Result))!));

                    return result;
                }

                default: throw new NotImplementedException();
            }
        }
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
