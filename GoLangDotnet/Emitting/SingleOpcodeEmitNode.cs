using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public record SingleOpcodeEmitNode(OpCode OpCode, object? Value = null) : IEmitNode
{
    public Type ResultType => Value?.GetType() ?? typeof(void);

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        switch (Value)
        {
            case int num:
                generator.Emit(OpCode, num);
                break;

            case long num:
                generator.Emit(OpCode, num);
                break;

            case float num:
                generator.Emit(OpCode, num);
                break;

            case double num:
                generator.Emit(OpCode, num);
                break;

            case LabelEmitNode label:
                generator.Emit(OpCode, label.Label!.Value);
                break;

            case null:
                generator.Emit(OpCode);
                break;

            default: throw new NotImplementedException();
        }
    }

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
    }
}
