using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public delegate void EmitDelegate(ILGenerator generator);

public record DelegatedEmitNode(EmitDelegate emitDelegate, Type ResultType) : IEmitNode
{
    public void Emit(MethodBuilder methodBuilder, ILGenerator iLGenerator) => emitDelegate(iLGenerator);
}
