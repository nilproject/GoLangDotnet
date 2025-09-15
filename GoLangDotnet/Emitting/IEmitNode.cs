using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public interface IEmitNode
{
    void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator);

    void Emit(MethodBuilder methodBuilder, ILGenerator generator);

    Type ResultType { get; }
}
