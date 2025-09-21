using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record LoadVariableEmitNode(Variable Variable, bool Address = false) : IEmitNode
{
    public Type ResultType => Variable.Type;

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        if (Variable.ClrLocalVariableInfo != null)
            EmitHelpers.EmitLoadVar(generator, Variable.ClrLocalVariableInfo, Address);
        else if (Variable.ClrParameterInfo != null)
            EmitHelpers.EmitLoadArg(generator, Variable.ClrParameterInfo);
        else if (Variable.ClrPropertyInfo != null)
            EmitHelpers.EmitCall(generator, Variable.ClrPropertyInfo.GetMethod!);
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
