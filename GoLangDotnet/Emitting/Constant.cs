using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public class Constant(object? value) : IEmitNode
{
    public Type ResultType => Value?.GetType() ?? typeof(void);

    public object? Value { get; set; } = value;

    private int _stringToken = -1;

    public void Emit(ILGenerator generator)
    {
        var value = Value;

        if (value?.GetType().IsConstructedGenericType is true
            && value.GetType().GetGenericTypeDefinition() == typeof(Lazy<>))
        {
            value = value.GetType().GetProperty(nameof(Lazy<>.Value))!.GetValue(value);
        }

        switch (value)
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
                generator.Emit(OpCodes.Ldstr, _stringToken);
                break;

            case Lazy<int> lazyInt:
                EmitHelpers.EmitPushConstant_I4(generator, lazyInt.Value);
                break;

            default: throw new NotImplementedException();
        }
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
        if (Value is string str)
        {
            _stringToken = module.GetStringMetadataToken(str);
        }
    }

    public override string ToString()
    {
        var valueStr = Value is string s ? '"' + s.Replace("\"", "\\\"") + '"' : Value ?? "null";
        return $"{nameof(Constant)} {{ {valueStr} }}";
    }
}
