using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public record ConvertEmitNode(Type SourceType, Type DestType) : IEmitNode
{
    public Type ResultType => DestType;

    public void Emit(ILGenerator generator)
    {
        EmitHelpers.EmitConvert(generator, SourceType, DestType, false);
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
    }
}
