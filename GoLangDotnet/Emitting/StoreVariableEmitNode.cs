using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record StoreVariableEmitNode(Variable Variable) : IEmitNode
{
    public Type ResultType => typeof(void);

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        if (Variable.ClrLocalVariableInfo != null)
            EmitHelpers.EmitStoreVar(generator, Variable.ClrLocalVariableInfo);
        else if (Variable.ClrParameterInfo != null)
            EmitHelpers.EmitStoreArg(generator, Variable.ClrParameterInfo);
        else
            throw new NotImplementedException();
    }

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
        if (Variable.ClrPropertyInfo is null
            && Variable.ClrParameterInfo is null or { IsRetval: true }
            && Variable.ClrLocalVariableInfo is null
            && Variable.ClrFieldInfo is null)
        {
            Variable.ClrLocalVariableInfo = generator.DeclareLocal(Variable.Type);
        }
    }
}
