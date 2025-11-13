using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record EmitNodePatch(IEmitNode Original, IEmitNode Next) : IEmitNode
{
    public Type ResultType => Next.ResultType;

    public void Emit(ILGenerator iLGenerator)
    {
        Original.Emit(iLGenerator);
        Next.Emit(iLGenerator);
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
    }
}
