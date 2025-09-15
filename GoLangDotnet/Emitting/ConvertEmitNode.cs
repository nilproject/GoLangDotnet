using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public record ConvertEmitNode(Type SourceType, Type DestType) : IEmitNode
{
    public Type ResultType => DestType;

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        EmitHelpers.EmitConvert(generator, SourceType, DestType, false);
    }

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
    }
}
