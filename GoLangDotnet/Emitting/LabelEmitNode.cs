using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record LabelEmitNode : IEmitNode
{
    public Type ResultType => typeof(void);

    public Label? Label { get; private set; }

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator) => generator.MarkLabel(Label.Value);

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
        if (Label.HasValue)
            throw new InvalidOperationException("Label redefinition");

        Label = generator.DefineLabel();
    }
}
