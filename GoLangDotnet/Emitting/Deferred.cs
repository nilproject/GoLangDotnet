using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record Deferred(Func<IEmitNode?> EmitNodeFactory) : IEmitNode
{
    private IEmitNode? _emitNode;
    public IEmitNode? EmitNode => _emitNode ??= EmitNodeFactory();

    public Type ResultType => EmitNode?.ResultType!;

    public void Emit(ILGenerator generator) => EmitNode?.Emit(generator);

    public void Prepare(ModuleBuilder module, Scope functionScope) => EmitNode?.Prepare(module, functionScope);
}
