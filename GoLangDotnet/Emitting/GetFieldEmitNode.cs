using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public record GetFieldEmitNode(FieldInfo FieldInfo) : IEmitNode
{
    public Type ResultType => FieldInfo.FieldType;

    public void Emit(ILGenerator generator)
    {
        EmitHelpers.EmitLoadField(generator, FieldInfo);
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
    }
}
