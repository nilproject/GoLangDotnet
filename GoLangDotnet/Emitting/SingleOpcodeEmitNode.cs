using System;
using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record SingleOpcodeEmitNode(OpCode OpCode, object? Value = null) : IEmitNode
{
    public Type ResultType => (OpCode.OperandType == OperandType.InlineField ? (Value as FieldInfo)?.FieldType : Value?.GetType()) ?? typeof(void);

    private static readonly OpCode[] _baseOpcodesShortAlteration = new OpCode[256];
    private static readonly OpCode[] _feOpcodesShortAlteration = new OpCode[256];

    static SingleOpcodeEmitNode()
    {
        _baseOpcodesShortAlteration[OpCodes.Br.Value] = OpCodes.Brfalse_S;
        _baseOpcodesShortAlteration[OpCodes.Br.Value] = OpCodes.Br_S;
        _baseOpcodesShortAlteration[OpCodes.Brfalse.Value] = OpCodes.Brfalse_S;
        _baseOpcodesShortAlteration[OpCodes.Brtrue.Value] = OpCodes.Brtrue_S;
        _baseOpcodesShortAlteration[OpCodes.Beq.Value] = OpCodes.Beq_S;
        _baseOpcodesShortAlteration[OpCodes.Bge.Value] = OpCodes.Bge_S;
        _baseOpcodesShortAlteration[OpCodes.Bgt.Value] = OpCodes.Bgt_S;
        _baseOpcodesShortAlteration[OpCodes.Ble.Value] = OpCodes.Ble_S;
        _baseOpcodesShortAlteration[OpCodes.Blt.Value] = OpCodes.Blt_S;
        _baseOpcodesShortAlteration[OpCodes.Bne_Un.Value] = OpCodes.Bne_Un_S;
        _baseOpcodesShortAlteration[OpCodes.Bge_Un.Value] = OpCodes.Bge_Un_S;
        _baseOpcodesShortAlteration[OpCodes.Bgt_Un.Value] = OpCodes.Bgt_Un_S;
        _baseOpcodesShortAlteration[OpCodes.Ble_Un.Value] = OpCodes.Ble_Un_S;
        _baseOpcodesShortAlteration[OpCodes.Blt_Un.Value] = OpCodes.Blt_Un_S;
        _baseOpcodesShortAlteration[OpCodes.Leave.Value] = OpCodes.Leave_S;
        _baseOpcodesShortAlteration[OpCodes.Ldc_I4.Value] = OpCodes.Ldc_I4_S;

        _feOpcodesShortAlteration[OpCodes.Ldarg.Value & 0xff] = OpCodes.Ldarg_S;
        _feOpcodesShortAlteration[OpCodes.Ldarga.Value & 0xff] = OpCodes.Ldarga_S;
        _feOpcodesShortAlteration[OpCodes.Starg.Value & 0xff] = OpCodes.Starg_S;
        _feOpcodesShortAlteration[OpCodes.Ldloc.Value & 0xff] = OpCodes.Ldloc_S;
        _feOpcodesShortAlteration[OpCodes.Ldloca.Value & 0xff] = OpCodes.Ldloca_S;
        _feOpcodesShortAlteration[OpCodes.Stloc.Value & 0xff] = OpCodes.Stloc_S;
    }

    public void Emit(ILGenerator generator)
    {
        var alterOpcode = OpCode.Value >= 0 ? _baseOpcodesShortAlteration[OpCode.Value] : default;

        var value = Value;

        if (value?.GetType().IsConstructedGenericType is true
            && value.GetType().GetGenericTypeDefinition() == typeof(Lazy<>))
        {
            value = value.GetType().GetProperty(nameof(Lazy<>.Value))!.GetValue(value);
        }

        switch (value)
        {
            case int num:
                //if (alterOpcode != default && num < 256)
                //    generator.Emit(alterOpcode, num);
                //else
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
            {
                //if (alterOpcode != default && label.Label!.Value.Id < 256)
                //    generator.Emit(alterOpcode, label.Label!.Value);
                //else

                generator.Emit(OpCode, label);
                break;
            }

            case FieldInfo fieldInfo:
                generator.Emit(OpCode, fieldInfo);
                break;

            case FunctionContext functionContext:
                generator.Emit(OpCode, functionContext.ClrMethodInfo ?? throw new InvalidOperationException());
                break;

            case MethodInfo method:
                generator.Emit(OpCode, method);
                break;

            case Type type:
                generator.Emit(OpCode, type);
                break;

            case null:
                generator.Emit(OpCode);
                break;

            default: throw new NotImplementedException();
        }
    }

    public void Prepare(ModuleBuilder module, Scope scope)
    {
    }
}
