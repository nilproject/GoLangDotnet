using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public class Constant(object? value) : IEmitNode
{
    public Type ResultType => Value?.GetType() ?? typeof(void);

    public object? Value { get; set; } = value;

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        switch (Value)
        {
            case int num:
                EmitHelpers.EmitPushConstant_I4(generator, num);
                break;

            case long num:
                generator.Emit(OpCodes.Ldc_I8, num);
                break;

            case float num:
                generator.Emit(OpCodes.Ldc_R4, num);
                break;

            case double num:
                generator.Emit(OpCodes.Ldc_R8, num);
                break;

            case null:
                generator.Emit(OpCodes.Ldnull);
                break;

            case string str:
                var token = (methodBuilder.Module as ModuleBuilder)!.GetStringMetadataToken(str);
                generator.Emit(OpCodes.Ldstr, token);
                break;

            default: throw new NotImplementedException();
        }
    }

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
    }

    public override string ToString()
    {
        var valueStr = Value is string s ? '"' + s.Replace("\"", "\\\"") + '"' : Value ?? "null";
        return $"{nameof(Constant)} {{ {valueStr} }}";
    }
}
