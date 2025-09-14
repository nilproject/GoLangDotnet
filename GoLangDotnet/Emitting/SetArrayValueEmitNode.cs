using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record SetArrayValueEmitNode(bool DuplicateArrayInStack, IEmitNode[] ValueSource, IEmitNode[] IndexSource) : IEmitNode
{
    public Type? ResultType => DuplicateArrayInStack ? ValueSource.LastOrDefault()?.ResultType?.MakeArrayType() : typeof(void);

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        if (DuplicateArrayInStack)
            generator.Emit(OpCodes.Dup);

        foreach (var node in IndexSource)
            node.Emit(methodBuilder, generator);

        foreach (var node in ValueSource)
            node.Emit(methodBuilder, generator);

        EmitHelpers.EmitStoreArrayElem(generator, ValueSource[^1].ResultType!);
    }
}
