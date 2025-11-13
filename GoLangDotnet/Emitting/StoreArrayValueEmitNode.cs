using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record StoreArrayValueEmitNode(Type ArrayItemType) : IEmitNode
{
    public Type ResultType => typeof(void);

    public void Emit(ILGenerator generator)
    {
        EmitHelpers.EmitStoreArrayElem(generator, ArrayItemType);
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
    }
}
