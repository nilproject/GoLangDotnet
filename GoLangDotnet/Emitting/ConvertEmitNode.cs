using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record ConvertEmitNode(Type SourceType, Type DestType) : IEmitNode
{
    public Type ResultType => DestType;

    public void Emit(ILGenerator generator)
    {
        EmitHelpers.EmitConvert(generator, SourceType, DestType, false);
    }

    public void Prepare(ModuleBuilder module, Scope scope)
    {
    }
}
