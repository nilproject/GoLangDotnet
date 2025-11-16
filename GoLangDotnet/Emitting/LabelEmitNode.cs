using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record LabelEmitNode : IEmitNode
{
    public Type ResultType => typeof(void);

    private Label? _label;

    public virtual void Emit(ILGenerator generator)
    {
        generator.MarkLabel(GetLabel(generator));
    }

    public Label GetLabel(ILGenerator generator) => _label ??= generator.DefineLabel();

    public virtual void Prepare(ModuleBuilder? module, Scope scope)
    {
        //if (Label.HasValue)
        //    throw new InvalidOperationException("Label redefinition");

        //Label = generator.DefineLabel();
    }
}

internal record StateLabelEmitNode() : LabelEmitNode
{
#if DEBUG
    private static volatile int _debugIndexCounter;
    public int DebugIndex = Interlocked.Increment(ref _debugIndexCounter);
#endif

    public List<StateLabelEmitNode>? Children;

    public int? Id;
    public int? ChildrenIdRangeEnd;

    public override void Prepare(ModuleBuilder? module, Scope scope)
    {
        base.Prepare(module, scope);

        //if (Children is not null)
        //    foreach (var child in Children)
        //        child.Prepare(module, methodBody, generator);
    }
}
