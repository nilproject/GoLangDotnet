using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public enum PropertyEmitMode
{
    Invalid,
    Get,
    Set,
}

public record PropertyEmitNode(PropertyInfo PropertyInfo, PropertyEmitMode Mode) : IEmitNode
{
    public Type ResultType => PropertyInfo.PropertyType;
    public PropertyInfo PropertyInfo { get; } = PropertyInfo;
    public PropertyEmitMode Mode { get; set; } = Mode;

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        switch (Mode)
        {
            case PropertyEmitMode.Get:
                EmitHelpers.EmitCall(generator, PropertyInfo.GetMethod!);
                break;

            case PropertyEmitMode.Set:

                EmitHelpers.EmitCall(generator, PropertyInfo.SetMethod!);
                break;

            default: throw new InvalidOperationException();
        }
    }

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
    }
}
