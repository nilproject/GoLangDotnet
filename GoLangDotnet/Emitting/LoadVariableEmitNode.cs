using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record LoadVariableEmitNode(Variable Variable, bool UseAddress = false) : IEmitNode
{
    public bool UseAddress = UseAddress;

    public Type ResultType => Variable.Type;

    public virtual void Emit(ILGenerator generator)
    {
        EmitCore(generator, Variable, UseAddress);
    }

    protected static void EmitCore(ILGenerator generator, Variable variable, bool address)
    {
        if (variable.ClrLocalVariableInfo != null)
        {
            if (variable.IsBacked)
            {
                generator.Emit(OpCodes.Ldarg_0);
                EmitHelpers.EmitLoadField(generator, variable.ClrFieldInfo!, address);
            }
            else
                EmitHelpers.EmitLoadVar(generator, variable.ClrLocalVariableInfo, address);
        }
        else if (variable.ClrParameterInfo != null)
            EmitHelpers.EmitLoadPrm(generator, variable.ClrParameterInfo, address);
        //else if (variable.ClrFieldInfo != null)
        //    EmitHelpers.EmitLoadField(generator, variable.ClrFieldInfo, address);
        //else if (variable.ClrPropertyInfo != null)
        //    EmitHelpers.EmitCall(generator, variable.ClrPropertyInfo.GetMethod!);
        else
            throw new NotImplementedException();
    }

    public virtual void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
        if (Variable.ClrParameterInfo is null or { IsRetval: true }
            && Variable.ClrLocalVariableInfo is null)
        {
            Variable.ClrLocalVariableInfo = generator.DeclareLocal(Variable.Type);
        }
    }
}
