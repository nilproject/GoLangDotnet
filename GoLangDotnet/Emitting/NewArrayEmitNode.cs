using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public class NewArrayEmitNode(Type type, int size) : IEmitNode
{
    public Type ResultType { get; } = type.MakeArrayType();

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        EmitHelpers.EmitPushConstant_I4(generator, size);
        generator.Emit(OpCodes.Newarr, type);
    }

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
    }
}
