using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record RestoreVariablesEmitNode(StateMachineData StateMachineData, Scope Scope) : IEmitNode
{
    private const FieldAttributes _stateMachineFieldAttributes = FieldAttributes.RTSpecialName | FieldAttributes.Public;

    public Type ResultType => typeof(void);

    public void Emit(ILGenerator generator)
    {
        if (StateMachineData.StateTypeBuilder == null)
            throw new InvalidOperationException();

        generator.Emit(OpCodes.Ldarg_0);

        var backedVarNames = new HashSet<string>();
        foreach (var ent in Scope.Entities)
        {
            Debug.Assert(ent.Value.ClrLocalVariableInfo is not null || ent.Value.ClrParameterInfo is not null);
            Debug.Assert(ent.Value.ClrFieldInfo is null);

            var name = ent.Key;
            for (var i = 0; !backedVarNames.Add(name); i++)
                name = ent.Key + i;

            ent.Value.ClrFieldInfo = StateMachineData.StateTypeBuilder.DefineField("<var>" + name, ent.Value.Type, _stateMachineFieldAttributes);

            if (backedVarNames.Count < Scope.Entities.Count)
                generator.Emit(OpCodes.Dup);

            EmitHelpers.EmitLoadField(generator, ent.Value.ClrFieldInfo);

            if (ent.Value.ClrParameterInfo is not null)
                EmitHelpers.EmitStorePrm(generator, ent.Value.ClrParameterInfo);
            else
                EmitHelpers.EmitStoreVar(generator, ent.Value.ClrLocalVariableInfo!);
        }
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
        if (StateMachineData.StateTypeBuilder == null)
            throw new InvalidOperationException();
    }
}
