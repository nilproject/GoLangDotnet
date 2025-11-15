using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record SetFieldEmitNode(Field Field) : IEmitNode
{
    public Type ResultType => Field.Type;

    public void Emit(ILGenerator generator)
    {
        if (Field.ClrFieldInfo != null)
            generator.Emit(OpCodes.Stfld, Field.ClrFieldInfo);
        else if (Field.ClrPropertyInfo != null)
            EmitHelpers.EmitCall(generator, Field.ClrPropertyInfo.SetMethod!);
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
    }
}
