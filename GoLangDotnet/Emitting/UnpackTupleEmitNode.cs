using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal class UnpackTupleEmitNode(Type tupleType, Type[] targetTypes) : IEmitNode
{
    public Type ResultType => tupleType;

    public Variable? TempVariable { get; private set; }

    public void Emit(ILGenerator generator)
    {
        generator.Emit(OpCodes.Dup);
        EmitHelpers.EmitStoreVar(generator, TempVariable!.ClrLocalVariableInfo!);

        if (tupleType.IsValueType)
        {
            var fields = tupleType.GetFields();
            for (var i = 0; i < fields.Length; i++)
            {
                if (i > 0)
                    EmitHelpers.EmitLoadVar(generator, TempVariable!.ClrLocalVariableInfo!);

                generator.Emit(OpCodes.Ldfld, fields[i]);

                if (targetTypes[i] != fields[i].FieldType)
                    EmitHelpers.EmitConvert(generator, fields[i].FieldType, targetTypes[i], false);
            }
        }
        else
        {
            var props = tupleType.GetProperties();
            for (var i = 0; i < props.Length; i++)
            {
                if (i > 0)
                    EmitHelpers.EmitLoadVar(generator, TempVariable!.ClrLocalVariableInfo!);

                EmitHelpers.EmitCall(generator, props[i].GetMethod ?? throw new InvalidOperationException("Something gone wrong"));

                if (targetTypes[i] != props[i].PropertyType)
                    EmitHelpers.EmitConvert(generator, props[i].PropertyType, targetTypes[i], false);
            }
        }
    }

    public void Prepare(ModuleBuilder module, Scope scope)
    {
        if (TempVariable != null)
            return;

        var varName = "<temp>" + tupleType.Name;
        if (!scope.Entities.TryGetValue(varName, out var tempVar))
            TempVariable = scope.Entities[varName] = new(varName, tupleType, null!);
    }
}
