using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record StoreArrayValueEmitNode(Type ArrayItemType) : IEmitNode
{
    public Type ResultType => typeof(void);

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        EmitHelpers.EmitStoreArrayElem(generator, ArrayItemType);
    }

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
    }
}
