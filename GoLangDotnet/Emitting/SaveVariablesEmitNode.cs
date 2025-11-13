using System.Diagnostics;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record SaveVariablesEmitNode(StateMachineData StateMachineData, Scope Scope) : IEmitNode
{
    public Type ResultType => typeof(void);

    public void Emit(ILGenerator generator)
    {
        if (StateMachineData.StateTypeBuilder == null)
            throw new InvalidOperationException();

        generator.Emit(OpCodes.Ldarg_0);

        var varIndex = 0;
        foreach (var ent in Scope.Entities)
        {
            Debug.Assert(ent.Value.ClrLocalVariableInfo is not null || ent.Value.ClrParameterInfo is not null);
            Debug.Assert(ent.Value.ClrFieldInfo is not null);

            if (++varIndex < Scope.Entities.Count)
                generator.Emit(OpCodes.Dup);

            if (ent.Value.ClrParameterInfo is not null)
                EmitHelpers.EmitLoadPrm(generator, ent.Value.ClrParameterInfo);
            else
                EmitHelpers.EmitLoadVar(generator, ent.Value.ClrLocalVariableInfo!);

            generator.Emit(OpCodes.Stfld, ent.Value.ClrFieldInfo);
        }
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
        if (StateMachineData.StateTypeBuilder == null)
            throw new InvalidOperationException();
    }
}
