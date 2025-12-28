using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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

    public Type ResultType => TaskSourceNode.ResultType.IsConstructedGenericType && TaskSourceNode.ResultType.GetCustomAttribute<AsyncMethodBuilderAttribute>() is not null
        ? TaskSourceNode.ResultType.GetGenericArguments()[0]
        : TaskSourceNode.ResultType;

    public void Emit(ILGenerator generator)
    {
        if (_resumeLabel != null)
        {
            new StoreVariableEmitNode(_tempVar!).Emit(generator);

            var loadScopeEmitNode = new LoadVariableEmitNode(Scope.Function!.ClosureVariable!);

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
        if (_resumeLabel is not null)
            return;

        var taskGenericType =
            TaskSourceNode.ResultType.IsConstructedGenericType
            ? TaskSourceNode.ResultType.GetGenericTypeDefinition()
            : typeof(void);

        if (taskGenericType == typeof(Task<>) || taskGenericType == typeof(ValueTask<>))
        {
            if (Scope.Function!.StateMachine is null)
            {
                Scope.Function!.StateMachine = new()
                {
                    ResultField = new Field("<result>", Scope.Function.ReturnType)
                };
                Scope.Function.ReturnType = Scope.Function.ReturnType == typeof(void)
                    ? typeof(ValueTask)
                    : typeof(ValueTask<>).MakeGenericType(Scope.Function.ReturnType);
                Scope.Function.ClosureVariable = new("<>closure", typeof(object), scope);
            }

            var stateMachine = Scope.Function.StateMachine;

            _resumeLabel = new StateLabelEmitNode();
            stateMachine.ResumeLabels.Add(_resumeLabel);

            _tempVar = Scope.Entities.Values.FirstOrDefault(x => x.Type == TaskSourceNode.ResultType);
            if (_tempVar is null)
            {
                _tempVar = new Variable("<task>" + Scope.Entities.Values.Count(static x => x.Name.StartsWith("<task>")), TaskSourceNode.ResultType, Scope);
                Scope.Entities.Add(_tempVar.Name, _tempVar);
            }

            var getAwaiterMethod = _tempVar.Type.GetMethod(nameof(ValueTask<>.GetAwaiter))!;
            if (getAwaiterMethod.ReturnType.IsValueType)
            {
                _reLoadValueEmitNode = new ReLoadValueEmitNode(getAwaiterMethod.ReturnType, true);
                _reLoadValueEmitNode.Prepare(module, scope);
            }
        }
    }
}
