using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public interface IEmitNode
{
    void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator);

    void Emit(ILGenerator generator);

    Type ResultType { get; }
}
