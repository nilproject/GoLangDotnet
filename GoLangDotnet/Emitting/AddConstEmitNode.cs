using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public record AddConstEmitNode(object Constant) : IEmitNode
{
    public Type ResultType => Constant.GetType();

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        throw new NotImplementedException();
    }

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
    }
}
