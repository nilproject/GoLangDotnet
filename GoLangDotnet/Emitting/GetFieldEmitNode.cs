using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record GetFieldEmitNode(Field Field, bool UseAddress = false) : IEmitNode
{
    public bool UseAddress = UseAddress;

    public Type ResultType => Field.Type;

    public void Emit(ILGenerator generator)
    {
        if (Field.ClrFieldInfo != null)
            EmitHelpers.EmitLoadField(generator, Field.ClrFieldInfo, UseAddress);
        else if (Field.ClrPropertyInfo != null)
            EmitHelpers.EmitCall(generator, Field.ClrPropertyInfo.GetMethod!);
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
    }
}
