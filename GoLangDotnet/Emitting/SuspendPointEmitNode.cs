using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace GoLangDotnet.Emitting;

internal record SuspendPointEmitNode(IEmitNode TaskSourceNode, Scope Scope) : IEmitNode
{
    private StateLabelEmitNode? _resumeLabel;
    private Variable? _tempVar;
    private ReLoadValueEmitNode? _reLoadValueEmitNode;

    public Type ResultType => TaskSourceNode.ResultType.IsConstructedGenericType ? TaskSourceNode.ResultType.GetGenericArguments()[0] : TaskSourceNode.ResultType;

    public void Emit(ILGenerator generator)
    {
        if (_resumeLabel != null)
        {
            new StoreVariableEmitNode(_tempVar!).Emit(generator);

            var loadScopeEmitNode = new LoadVariableEmitNode(Scope.Function!.ExternScopeVariable!);

            loadScopeEmitNode.Emit(generator);
            generator.EmitLoadField(_tempVar!.ClrFieldInfo!, true);

            var getAwaiterMethod = _tempVar.Type.GetMethod(nameof(ValueTask<>.GetAwaiter))!;
            generator.EmitCall(getAwaiterMethod);
            _reLoadValueEmitNode!.Emit(generator);

            loadScopeEmitNode.Emit(generator);
            generator.EmitLoadField(Scope.Function.StateMachine!.ContinueAction.ClrFieldInfo!);
            generator.EmitCall(getAwaiterMethod.ReturnType.GetMethod(nameof(ValueTaskAwaiter.OnCompleted))!);
            loadScopeEmitNode.Emit(generator);
            generator.EmitPushConstant_I4(_resumeLabel.Id!.Value);
            generator.Emit(OpCodes.Stfld, Scope.Function.StateMachine.StateIndex.ClrFieldInfo!);
            generator.Emit(OpCodes.Br, Scope.Function.StateMachine.SuspendLabel);

            generator.MarkLabel(_resumeLabel);

            loadScopeEmitNode.Emit(generator);
            generator.EmitLoadField(_tempVar!.ClrFieldInfo!, true);
            generator.EmitCall(_tempVar.Type.GetProperty(nameof(ValueTask<>.Result))!.GetMethod!);
        }
    }

    public void Prepare(ModuleBuilder module, Scope scope)
    {
        var taskGenericType =
            TaskSourceNode.ResultType.IsConstructedGenericType
            ? TaskSourceNode.ResultType.GetGenericTypeDefinition()
            : typeof(void);

        if (taskGenericType == typeof(Task<>) || taskGenericType == typeof(ValueTask<>))
        {
            if (Scope.Function!.StateMachine is null)
                Scope.Function!.StateMachine = new();

            var stateMachine = Scope.Function.StateMachine;

            _resumeLabel = new StateLabelEmitNode();
            stateMachine.ResumeLabels.Add(_resumeLabel);

            _tempVar = Scope.Function.StateMachine.TasksVars.FirstOrDefault(x => x.Type == TaskSourceNode.ResultType);
            if (_tempVar is null)
            {
                _tempVar = new Variable("<task>" + Scope.Function.StateMachine.TasksVars.Count, TaskSourceNode.ResultType, Scope);
                Scope.Function.StateMachine.TasksVars.Add(_tempVar);
            }

            var getAwaiterMethod = _tempVar.Type.GetMethod(nameof(ValueTask<>.GetAwaiter))!;
            if (getAwaiterMethod.ReturnType.IsValueType)
            {
                _reLoadValueEmitNode = new ReLoadValueEmitNode(getAwaiterMethod.ReturnType, true);
                _reLoadValueEmitNode.Prepare(module, scope);
            }

            /*_emitNodes = [];

            _emitNodes.Add(new StoreVariableEmitNode(_tempVar));

            _emitNodes.Add(new LoadVariableEmitNode(_tempVar, true));

            _emitNodes.Add(new CallEmitNode(_tempVar.Type.GetMethod(nameof(ValueTask<>.GetAwaiter))!));
            _emitNodes.Add(new ReLoadValueEmitNode(_emitNodes[^1].ResultType, true));
            _emitNodes.Add(new LoadVariableEmitNode(Scope.Function.ExternScopeVariable!));
            _emitNodes.Add(new GetFieldEmitNode(stateMachine.ContinueAction));
            _emitNodes.Add(new CallEmitNode(_emitNodes[^3].ResultType.GetMethod(nameof(ValueTaskAwaiter.OnCompleted))!));

            _emitNodes.Add(new LoadVariableEmitNode(Scope.Function.ExternScopeVariable!));
            _emitNodes.Add(new Constant(new Lazy<int>(() => _resumeLabel.Id!.Value)));
            _emitNodes.Add(new SetFieldEmitNode(stateMachine.StateIndex));

            _emitNodes.Add(new SingleOpcodeEmitNode(OpCodes.Br, stateMachine.SuspendLabel));

            _emitNodes.Add(_resumeLabel);

            _emitNodes.Add(new LoadVariableEmitNode(_tempVar, true));
            _emitNodes.Add(new GetPropertyEmitNode(_tempVar.Type.GetProperty(nameof(ValueTask<>.Result))!));

            foreach (var node in _emitNodes)
                node.Prepare(module, scope);*/
        }
    }
}
