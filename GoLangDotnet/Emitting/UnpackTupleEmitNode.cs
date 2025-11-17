using System;
using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal class UnpackTupleEmitNode(Type tupleType, ParameterItem[] targetParameters) : IEmitNode
{
    public Type ResultType => tupleType;

    public Variable? TempVariable { get; private set; }

    public void Emit(ILGenerator generator)
    {
        EmitHelpers.EmitStoreVar(generator, TempVariable!.ClrLocalVariableInfo!);
        MemberInfo[] fields = tupleType.IsValueType ? tupleType.GetFields() : tupleType.GetProperties();
        var argsCount = fields.Length;
        for (var i = 0; i < argsCount; i++)
        {
            if (i >= targetParameters.Length - 1 && targetParameters[^1].IsRestParameter)
            {
                if (i == targetParameters.Length - 1)
                {
                    generator.EmitPushConstant_I4(argsCount - targetParameters.Length + 1);
                    generator.Emit(OpCodes.Newarr, targetParameters[^1].Type.GetElementType()!);
                }

                generator.Emit(OpCodes.Dup);

                generator.EmitPushConstant_I4(i - targetParameters.Length + 1);

                var valueType = loadValue(generator, fields, i, TempVariable!.ClrLocalVariableInfo!);

                EmitHelpers.EmitConvert(generator, valueType, targetParameters[^1].Type.GetElementType()!, false);

                generator.EmitStoreArrayElem(targetParameters[^1].Type.GetElementType()!);
            }
            else
            {
                var valueType = loadValue(generator, fields, i, TempVariable!.ClrLocalVariableInfo!);

                if (targetParameters[i].Type != valueType)
                    EmitHelpers.EmitConvert(generator, valueType, targetParameters[i].Type, false);
            }
        }

        static Type loadValue(ILGenerator generator, MemberInfo[] fields, int i, LocalVariableInfo localVariableInfo)
        {
            EmitHelpers.EmitLoadVar(generator, localVariableInfo);

            switch (fields[i])
            {
                case FieldInfo field:
                    generator.Emit(OpCodes.Ldfld, field);
                    return field.FieldType;

                case PropertyInfo property:
                    generator.EmitCall(property.GetMethod ?? throw new InvalidOperationException("Something gone wrong"));
                    return property.PropertyType;

                default: throw new InvalidOperationException();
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
