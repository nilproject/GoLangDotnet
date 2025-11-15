using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record StoreVariableEmitNode(Variable Variable) : IEmitNode
{
    public Type ResultType => typeof(void);

    public void Emit(ILGenerator generator)
    {
        if (Variable.ClrLocalVariableInfo != null)
        {
            EmitHelpers.EmitStoreVar(generator, Variable.ClrLocalVariableInfo);

            if (Variable.IsBacked)
            {
                generator.Emit(OpCodes.Ldarg_0);
                EmitHelpers.EmitLoadVar(generator, Variable.ClrLocalVariableInfo);
                generator.Emit(OpCodes.Stfld, Variable.ClrFieldInfo!);
            }
        }
        else if (Variable.ClrParameterInfo != null)
            EmitHelpers.EmitStorePrm(generator, Variable.ClrParameterInfo);
        //else if (Variable.ClrFieldInfo != null)
        //    generator.Emit(OpCodes.Stfld, Variable.ClrFieldInfo);
        //else if (Variable.ClrPropertyInfo != null)
        //    EmitHelpers.EmitCall(generator, Variable.ClrPropertyInfo.SetMethod!);
        else
            throw new NotImplementedException();
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
        if (Variable.ClrParameterInfo is null or { IsRetval: true }
            && Variable.ClrLocalVariableInfo is null)
        {
            Variable.ClrLocalVariableInfo = generator.DeclareLocal(Variable.Type);
        }
    }
}
