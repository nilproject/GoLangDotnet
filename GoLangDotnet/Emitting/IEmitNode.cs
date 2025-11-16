using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal interface IEmitNode
{
    void Prepare(ModuleBuilder module, Scope functionScope);

    void Emit(ILGenerator generator);

    Type ResultType { get; }
}
