using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public record SetFieldEmitNode(FieldInfo FieldInfo) : IEmitNode
{
    public Type ResultType => FieldInfo.FieldType;

    public void Emit(ILGenerator generator)
    {
        generator.Emit(OpCodes.Stfld, FieldInfo);
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
    }
}
