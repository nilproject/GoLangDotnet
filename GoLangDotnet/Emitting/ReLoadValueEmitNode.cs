using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record ReLoadValueEmitNode(Type ValueType, bool UseAddress) : IEmitNode
{
    public Type ResultType => ValueType;
    public Variable? TempVariable { get; private set; }

    public void Emit(ILGenerator generator)
    {
        EmitHelpers.EmitStoreVar(generator, TempVariable!.ClrLocalVariableInfo!);
        EmitHelpers.EmitLoadVar(generator, TempVariable!.ClrLocalVariableInfo!, UseAddress);
    }

    public void Prepare(ModuleBuilder module, Scope scope)
    {
        if (TempVariable != null)
            return;

        var varName = "<temp>" + ValueType.Name;
        if (!scope.Entities.TryGetValue(varName, out var tempVar))
            TempVariable = scope.Entities[varName] = new(varName, ValueType, null!);
    }
}
