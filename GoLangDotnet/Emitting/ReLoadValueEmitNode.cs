using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record ReLoadValueEmitNode(Type ValueType, bool loadAddr) : IEmitNode
{
    public Type ResultType => ValueType;
    public LocalBuilder? TempVariable { get; private set; }

    public void Emit(ILGenerator generator)
    {
        EmitHelpers.EmitStoreVar(generator, TempVariable!);
        EmitHelpers.EmitLoadVar(generator, TempVariable!, loadAddr);
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
        if (TempVariable != null)
            return;

        for (int i = 0; i < methodBody.Count; i++)
        {
            if (ReferenceEquals(methodBody[i], this))
                break;

            if (methodBody[i] is UnpackTupleEmitNode unpackNode && unpackNode.ResultType == ValueType)
            {
                TempVariable = unpackNode.TempVariable;
                return;
            }
        }

        TempVariable = generator.DeclareLocal(ValueType);
    }
}
