using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal class UnpackTupleEmitNode(Type tupleType, Type[] targetTypes) : IEmitNode
{
    public Type ResultType => tupleType;

    public LocalBuilder? TempVariable { get; private set; }

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        generator.Emit(OpCodes.Dup);
        EmitHelpers.EmitStoreVar(generator, TempVariable!);

        if (tupleType.IsValueType)
        {
            var fields = tupleType.GetFields();
            for (var i = 0; i < fields.Length; i++)
            {
                if (i > 0)
                    EmitHelpers.EmitLoadVar(generator, TempVariable!);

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
                    EmitHelpers.EmitLoadVar(generator, TempVariable!);

                EmitHelpers.EmitCall(generator, props[i].GetMethod ?? throw new InvalidOperationException("Something gone wrong"));

                if (targetTypes[i] != props[i].PropertyType)
                    EmitHelpers.EmitConvert(generator, props[i].PropertyType, targetTypes[i], false);
            }
        }
    }

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
        if (TempVariable != null)
            return;

        for (int i = 0; i < methodBody.Count; i++)
        {
            if (methodBody[i] == this)
                break;

            if (methodBody[i] is UnpackTupleEmitNode unpackNode && unpackNode.ResultType == tupleType)
            {
                TempVariable = unpackNode.TempVariable;
                return;
            }
        }

        TempVariable = generator.DeclareLocal(tupleType);
    }
}
