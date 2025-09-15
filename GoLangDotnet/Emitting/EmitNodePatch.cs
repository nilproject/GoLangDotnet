using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record EmitNodePatch(IEmitNode Original, IEmitNode Next) : IEmitNode
{
    public Type ResultType => Next.ResultType;

    public void Emit(MethodBuilder methodBuilder, ILGenerator iLGenerator)
    {
        Original.Emit(methodBuilder, iLGenerator);
        Next.Emit(methodBuilder, iLGenerator);
    }

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
    }
}
