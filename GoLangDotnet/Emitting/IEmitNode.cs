using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public interface IEmitNode
{
    void Emit(MethodBuilder methodBuilder, ILGenerator generator);

    Type? ResultType { get; }
}
