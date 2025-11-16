using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record AddConstEmitNode(object Constant) : IEmitNode
{
    public Type ResultType => Constant.GetType();

    public void Emit(ILGenerator generator)
    {
        throw new NotImplementedException();
    }

    public void Prepare(ModuleBuilder module, Scope scope)
    {
    }
}
