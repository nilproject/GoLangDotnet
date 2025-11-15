using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace GoLangDotnet.Emitting;

internal class LexicalScopeEmitNode : IEmitNode
{
    private const FieldAttributes _stateMachineFieldAttributes = FieldAttributes.RTSpecialName | FieldAttributes.Public;

    private enum TypeOfNode
    {
        Invalid,
        Begin,
        End,
    }

    Type IEmitNode.ResultType => typeof(void);

    private TypeOfNode _type;

    private LexicalScopeEmitNode() { }

    void IEmitNode.Emit(ILGenerator generator)
    {
        switch (_type)
        {
            case TypeOfNode.Begin: generator.BeginScope(); break;
            case TypeOfNode.End: generator.EndScope(); break;
            default: throw new InvalidOperationException();
        }
    }

    void IEmitNode.Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
    }

    public record ScopeController(Scope Scope, FunctionContext Function, List<IEmitNode> EmitNodes, int StatesCount, StateLabelEmitNode PrevSuspendLabel) : IDisposable
    {
        public void Dispose()
        {
            if (Function.StateMachine is not null)
            {
                if (StatesCount < Function.StateMachine.ResumeLabels.Count && Scope.Entities.Count > 0)
                {
                    foreach (var ent in Scope.Entities)
                    {
                        ent.Value.ClrFieldInfo = Function.ExternScope!.DefineField("<var>" + ent.Key, ent.Value.Type, _stateMachineFieldAttributes);
                    }

                    var newResumeLabel = new StateLabelEmitNode() { Children = Function.StateMachine.ResumeLabels[StatesCount..] };

                    Function.StateMachine.ResumeLabels.RemoveRange(StatesCount, newResumeLabel.Children.Count);
                    Function.StateMachine.ResumeLabels.Add(newResumeLabel);

                    var stepOverLabel = new LabelEmitNode();

                    EmitNodes.InsertRange(1, [ // after begin
                        new SingleOpcodeEmitNode(OpCodes.Br, stepOverLabel),
                        newResumeLabel,
                        //new RestoreVariablesEmitNode(Function.StateMachine, Scope),
                        ..newResumeLabel.Children.SelectMany(label => {
                            if (label.Children is null)
                            {
                                return new IEmitNode[]
                                {
                                    //new SingleOpcodeEmitNode(OpCodes.Dup),
                                    new LoadVariableEmitNode(Function.ExternScopeVariable!),
                                    new GetFieldEmitNode(Function.StateMachine.StateIndex),
                                    new SingleOpcodeEmitNode(OpCodes.Ldc_I4, new Lazy<int>(() => label.Id!.Value)),
                                    new SingleOpcodeEmitNode(OpCodes.Ceq),
                                    new SingleOpcodeEmitNode(OpCodes.Brtrue, label)
                                };
                            }
                            else
                            {
                                return
                                [
                                    //new SingleOpcodeEmitNode(OpCodes.Dup),
                                    new LoadVariableEmitNode(Function.ExternScopeVariable!),
                                    new GetFieldEmitNode(Function.StateMachine.StateIndex),
                                    new SingleOpcodeEmitNode(OpCodes.Ldc_I4, new Lazy<int>(() => label.ChildrenIdRangeEnd!.Value)),
                                    new SingleOpcodeEmitNode(OpCodes.Clt),
                                    new SingleOpcodeEmitNode(OpCodes.Brtrue, label)
                                ];
                            }
                        }),
                        stepOverLabel
                    ]);

                    var pathTroughtLabel = new LabelEmitNode();
                    EmitNodes.Add(new SingleOpcodeEmitNode(OpCodes.Br, pathTroughtLabel));

                    EmitNodes.Add(Function.StateMachine.SuspendLabel);

                    PrevSuspendLabel.Children ??= [];
                    PrevSuspendLabel.Children.Add(Function.StateMachine.SuspendLabel);
                    Function.StateMachine.SuspendLabel = PrevSuspendLabel;

                    //EmitNodes.Add(new SaveVariablesEmitNode(Function.StateMachine, Scope));
                    EmitNodes.Add(new SingleOpcodeEmitNode(OpCodes.Br, Function.StateMachine.SuspendLabel));

                    EmitNodes.Add(pathTroughtLabel);
                }
            }

            EmitNodes?.Add(new LexicalScopeEmitNode { _type = TypeOfNode.End });
        }
    }

    public static ScopeController Scope(Scope scope, List<IEmitNode> emitNodes)
    {
        emitNodes.Add(new LexicalScopeEmitNode { _type = TypeOfNode.Begin });

        var function = scope.Function!;
        var statesCount = 0;
        var prevSuspendLabel = function.StateMachine?.SuspendLabel ?? new();
        if (function.StateMachine is not null)
        {
            function.StateMachine.SuspendLabel = new StateLabelEmitNode();
            statesCount = function.StateMachine.ResumeLabels.Count;
        }

        return new ScopeController(scope, function, emitNodes, statesCount, prevSuspendLabel);
    }

    public override string ToString() => _type.ToString();
}
