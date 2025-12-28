using System;
using System.Collections.Generic;
using System.Diagnostics;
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

    private readonly Scope _scope;
    private int _statesCount;
    private TypeOfNode _type;
    private StateLabelEmitNode? _resumeLabel;
    private LexicalScopeEmitNode? _anotherNode;
    private IEnumerable<IEmitNode> _innerEmitNodes;

    private LexicalScopeEmitNode(Scope scope)
    {
        var function = scope.Function!;
        if (function.StateMachine is not null)
            _statesCount = function.StateMachine.ResumeLabels.Count;

        _scope = scope;
    }

    void IEmitNode.Emit(ILGenerator generator)
    {
        switch (_type)
        {
            case TypeOfNode.Begin:
            {
                generator.BeginScope();

                foreach (var ent in _scope.Entities!)
                {
                    if (ent.Value.ClrParameterInfo is null or { IsRetval: true }
                        && ent.Value.ClrLocalVariableInfo is null)
                    {
                        ent.Value.ClrLocalVariableInfo = generator.DeclareLocal(ent.Value.Type);
                    }
                    else
                        Debug.Fail("check this");
                }

                if (_scope.Function!.StateMachine is not null)
                {
                    if (_statesCount < _anotherNode!._statesCount && _scope.Entities!.Count > 0)
                    {
                        foreach (var ent in _scope.Entities!)
                        {
                            if (ent.Value.ClrParameterInfo is null or { IsRetval: true }
                                && ent.Value.ClrLocalVariableInfo is null)
                            {
                                ent.Value.ClrLocalVariableInfo = generator.DeclareLocal(ent.Value.Type);
                            }

                            ent.Value.ClrFieldInfo = _scope.Function.ClosureTypeBuilder!.DefineField(
                                "<var>" + ent.Key, 
                                ent.Value.Type, 
                                _stateMachineFieldAttributes);
                        }

                        var stepOverLabel = generator.DefineLabel();

                        generator.Emit(OpCodes.Br, stepOverLabel);
                        generator.MarkLabel(_resumeLabel!);

                        foreach (var inner in _innerEmitNodes)
                        {
                            inner.Emit(generator);
                        }

                        generator.MarkLabel(stepOverLabel);
                    }
                }

                break;
            }

            case TypeOfNode.End:
            {
                generator.EndScope();
                break;
            }

            default: throw new InvalidOperationException();
        }
    }
    public void Prepare(ModuleBuilder module, Scope scope)
    {
        if (_resumeLabel is not null)
            return;

        _statesCount = _scope.Function!.StateMachine?.ResumeLabels.Count ?? 0;

        if (_type == TypeOfNode.End)
        {
            if (_statesCount > _anotherNode!._statesCount && _scope.Entities.Count > 0)
            {
                _resumeLabel = _anotherNode._resumeLabel = new StateLabelEmitNode()
                {
                    Children = _scope.Function.StateMachine!.ResumeLabels[_anotherNode!._statesCount..]
                };

                _scope.Function.StateMachine.ResumeLabels.RemoveRange(_anotherNode!._statesCount, _resumeLabel.Children.Count);
                _scope.Function.StateMachine.ResumeLabels.Add(_resumeLabel);

                _anotherNode._innerEmitNodes =
                    _resumeLabel
                    .Children!
                    .SelectMany(label =>
                    {
                        if (label.Children is null)
                        {
                            return new IEmitNode[]
                            {
                                new LoadVariableEmitNode(_scope.Function.ClosureVariable!),
                                new GetFieldEmitNode(_scope.Function.StateMachine.StateIndex),
                                new SingleOpcodeEmitNode(OpCodes.Ldc_I4, label.Id!.Value),
                                new SingleOpcodeEmitNode(OpCodes.Ceq),
                                new SingleOpcodeEmitNode(OpCodes.Brtrue, label)
                            };
                        }
                        else
                        {
                            return
                            [
                                new LoadVariableEmitNode(_scope.Function.ClosureVariable!),
                                new GetFieldEmitNode(_scope.Function.StateMachine.StateIndex),
                                new SingleOpcodeEmitNode(OpCodes.Ldc_I4, label.ChildrenIdRangeEnd!.Value),
                                new SingleOpcodeEmitNode(OpCodes.Clt),
                                new SingleOpcodeEmitNode(OpCodes.Brtrue, label)
                            ];
                        }
                    });
            }
        }
    }

    public record ScopeController(Scope Scope, List<IEmitNode> EmitNodes, LexicalScopeEmitNode BeginNode) : IDisposable
    {
        public void Dispose()
        {
            EmitNodes?.Add(BeginNode._anotherNode = new LexicalScopeEmitNode(Scope) { _type = TypeOfNode.End, _anotherNode = BeginNode });
        }
    }

    public static ScopeController Scope(Scope scope, List<IEmitNode> emitNodes)
    {
        var beginNode = new LexicalScopeEmitNode(scope) { _type = TypeOfNode.Begin };
        emitNodes.Add(beginNode);
        return new ScopeController(scope, emitNodes, beginNode);
    }

    public override string ToString() => _type.ToString();
}
