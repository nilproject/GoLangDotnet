using System.Net;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Threading.Channels;
using GoLangDotnet.Emitting;

namespace GoLangDotnet;

internal static class EmitHelpers
{
    private static readonly MethodInfo _wCSTRtoString = new Func<IntPtr, string>(Marshal.PtrToStringUni).Method;
    private static readonly MethodInfo _cSTRtoString = new Func<IntPtr, string>(Marshal.PtrToStringAnsi).Method;
    private static readonly Type _nullableType = typeof(Nullable<>);

    internal static bool Convertable(Type source, Type dest)
    {
        if (IsCompatible(source, dest))
            return false;
        if (source.IsValueType && dest == typeof(object))
        {
            return true;
        }
        if (dest == typeof(string))
        {
            if (source == typeof(char*)) // wchar_t
            {
                return true;
            }

            if (source == typeof(byte*)) // char
            {
                return true;
            }
        }
        if (dest == typeof(object))
        {
            if (source.IsPointer)
            {
                return true;
            }
        }
        throw new NotImplementedException();
    }

    internal static Type EmitConvert(this ILGenerator generator, Type sourceType, Type destType, bool extensionOnly)
    {
        if (IsCompatible(sourceType, destType))
            return sourceType;

        if (sourceType.IsValueType && (destType == typeof(object) || destType == _nullableType.MakeGenericType(sourceType)))
        {
            generator.Emit(OpCodes.Box, sourceType);
            return destType;
        }
        else if (destType.IsValueType && sourceType == _nullableType.MakeGenericType(destType))
        {
            generator.Emit(OpCodes.Unbox_Any, destType);
            return destType;
        }

        if (destType == typeof(string))
        {
            if (sourceType == typeof(char*)) // wchar_t
            {
                generator.Emit(OpCodes.Call, _wCSTRtoString);
                return typeof(string);
            }

            if (sourceType == typeof(byte*)) // char
            {
                generator.Emit(OpCodes.Call, _cSTRtoString);
                return typeof(string);
            }
        }

        var sourceTypeCode = Type.GetTypeCode(sourceType);
        var destTypeCode = Type.GetTypeCode(destType);
        if (sourceTypeCode is >= TypeCode.Boolean and <= TypeCode.Decimal
            && destTypeCode is >= TypeCode.Boolean and <= TypeCode.Decimal)
        {
            var sourceSize = GetTypeSize(sourceTypeCode);
            var destSize = GetTypeSize(destTypeCode);

            if (destTypeCode == TypeCode.Boolean)
                generator.Emit(OpCodes.Conv_I);

            if (destTypeCode == TypeCode.Double)
                generator.Emit(OpCodes.Conv_R8);

            if (destTypeCode == TypeCode.Single)
                generator.Emit(OpCodes.Conv_R4);

            if (sourceSize > destSize && extensionOnly)
                return sourceType;

            if (sourceSize == destSize)
                return destType;

            if (sourceSize < destSize)
            {
                if (((int)destTypeCode & 1) == 1 // signed
                    && ((int)sourceTypeCode & 1) == 1) // signed
                {
                    switch (destTypeCode)
                    {
                        case TypeCode.Int16:
                        case TypeCode.Int32:
                            generator.Emit(OpCodes.Conv_I4);
                            break;

                        case TypeCode.Int64:
                            generator.Emit(OpCodes.Conv_I8);
                            break;
                    }
                }

                return destType;
            }

            return destType;
        }

        if (sourceTypeCode == TypeCode.Object
            && destTypeCode == TypeCode.Object)
        {
            var sourceMethods = sourceType.GetMethods(BindingFlags.Public | BindingFlags.Static).ToList();

            for (var baseType = sourceType.BaseType; baseType != null; baseType = baseType.BaseType)
            {
                sourceMethods.AddRange(baseType.GetMethods(BindingFlags.Public | BindingFlags.Static));
            }

            foreach (var method in sourceMethods)
            {
                if (method.Name == "op_Implicit" && method.ReturnType == destType)
                {
                    generator.EmitCall(method);
                    return destType;
                }
            }
        }

        throw new NotImplementedException();
    }

    internal static bool IsCompatible(Type sourceType, Type destType)
    {
        if (sourceType == destType)
            return true;
        if (destType.IsValueType != sourceType.IsValueType)
            return false;
        if (sourceType.IsPointer != destType.IsPointer)
            return false;
        if (destType.IsAssignableFrom(sourceType))
            return true;
        else if (sourceType.IsPointer)
            return true;
        var sTypeCode = Type.GetTypeCode(sourceType);
        var dTypeCode = Type.GetTypeCode(destType);
        if (sTypeCode == TypeCode.Char)
            return dTypeCode == TypeCode.Char
                || dTypeCode == TypeCode.Int16
                || dTypeCode == TypeCode.UInt16;
        if ((sTypeCode >= TypeCode.SByte && sTypeCode <= TypeCode.UInt64)
            && (dTypeCode >= TypeCode.SByte && dTypeCode <= TypeCode.UInt64)
            && (((int)sTypeCode - 1) / 2 == ((int)dTypeCode - 1) / 2))
            return true;
        return false;
    }

    internal static int SizeOf(Type type)
    {
        switch (Type.GetTypeCode(type))
        {
            case TypeCode.Boolean: return sizeof(bool);
            case TypeCode.Byte: return sizeof(byte);
            case TypeCode.Char: return sizeof(char);
            case TypeCode.Decimal: return sizeof(decimal);
            case TypeCode.Double: return sizeof(double);
            case TypeCode.Int16: return sizeof(short);
            case TypeCode.Int32: return sizeof(int);
            case TypeCode.Int64: return sizeof(long);
            case TypeCode.SByte: return sizeof(sbyte);
            case TypeCode.Single: return sizeof(float);
            case TypeCode.UInt16: return sizeof(ushort);
            case TypeCode.UInt32: return sizeof(uint);
            case TypeCode.UInt64: return sizeof(ulong);
            default: return Marshal.SizeOf(type);
        }
    }

    public static int GetTypeSize(TypeCode sourceTypeCode)
    {
        return sourceTypeCode switch
        {
            TypeCode.Boolean => 1,
            TypeCode.Char => 2,
            TypeCode.Single => 4,
            >= TypeCode.SByte and <= TypeCode.Double => 1 << (((int)sourceTypeCode - 5) / 2),
            TypeCode.Decimal => 10,
            _ => -1
        };
    }

    internal static void EmitPushConstant_I4(this ILGenerator generator, int value)
    {
        switch (value)
        {
            case -1: generator.Emit(OpCodes.Ldc_I4_M1); break;
            case 0: generator.Emit(OpCodes.Ldc_I4_0); break;
            case 1: generator.Emit(OpCodes.Ldc_I4_1); break;
            case 2: generator.Emit(OpCodes.Ldc_I4_2); break;
            case 3: generator.Emit(OpCodes.Ldc_I4_3); break;
            case 4: generator.Emit(OpCodes.Ldc_I4_4); break;
            case 5: generator.Emit(OpCodes.Ldc_I4_5); break;
            case 6: generator.Emit(OpCodes.Ldc_I4_6); break;
            case 7: generator.Emit(OpCodes.Ldc_I4_7); break;
            case 8: generator.Emit(OpCodes.Ldc_I4_8); break;
            default:
            {
                if ((sbyte)value == value)
                    generator.Emit(OpCodes.Ldc_I4_S, (byte)value);
                else
                    generator.Emit(OpCodes.Ldc_I4, value);
                break;
            }
        }
    }

    internal static void EmitLoadVar(this ILGenerator generator, LocalVariableInfo variable, bool address = false)
    {
        if (address)
        {
            generator.Emit(variable.LocalIndex < 256 ? OpCodes.Ldloca_S : OpCodes.Ldloca, variable.LocalIndex);
            return;
        }

        switch (variable.LocalIndex)
        {
            case 0: generator.Emit(OpCodes.Ldloc_0); break;
            case 1: generator.Emit(OpCodes.Ldloc_1); break;
            case 2: generator.Emit(OpCodes.Ldloc_2); break;
            case 3: generator.Emit(OpCodes.Ldloc_3); break;
            default: generator.Emit(variable.LocalIndex < 256 ? OpCodes.Ldloc_S : OpCodes.Ldloc, variable.LocalIndex); break;
        }
    }

    internal static void EmitLoadField(this ILGenerator generator, FieldInfo field, bool address = false)
    {
        if (address)
            generator.Emit(OpCodes.Ldflda, field);
        else
            generator.Emit(OpCodes.Ldfld, field);
    }

    internal static void EmitStoreVar(this ILGenerator generator, LocalBuilder variable)
    {
        switch (variable.LocalIndex)
        {
            case 0: generator.Emit(OpCodes.Stloc_0); break;
            case 1: generator.Emit(OpCodes.Stloc_1); break;
            case 2: generator.Emit(OpCodes.Stloc_2); break;
            case 3: generator.Emit(OpCodes.Stloc_3); break;
            default: generator.Emit(variable.LocalIndex < 256 ? OpCodes.Stloc_S : OpCodes.Stloc, variable); break;
        }
    }

    internal static void EmitLoadPrm(this ILGenerator generator, ParameterInfo parameter, bool address = false)
    {
        int position = parameter.Position - 1;
        if (address)
        {
            generator.Emit(position < 256 ? OpCodes.Ldarga_S : OpCodes.Ldarga, position);
        }
        else
        {
            switch (position)
            {
                case 0: generator.Emit(OpCodes.Ldarg_0); break;
                case 1: generator.Emit(OpCodes.Ldarg_1); break;
                case 2: generator.Emit(OpCodes.Ldarg_2); break;
                case 3: generator.Emit(OpCodes.Ldarg_3); break;
                default: generator.Emit(position < 256 ? OpCodes.Ldarg_S : OpCodes.Ldarg, position); break;
            }
        }
    }

    internal static void EmitStorePrm(this ILGenerator generator, ParameterInfo parameter)
    {
        int position = parameter.Position - 1;
        generator.Emit(position < 256 ? OpCodes.Starg_S : OpCodes.Starg, position);
    }

    internal static void EmitStoreArrayElem(this ILGenerator generator, Type targetItemType)
    {
        if (!targetItemType.IsValueType && !targetItemType.IsPointer)
        {
            generator.Emit(OpCodes.Stelem_Ref);
            return;
        }

        switch (Type.GetTypeCode(targetItemType))
        {
            case TypeCode.Byte:
            case TypeCode.SByte: generator.Emit(OpCodes.Stelem_I1); break;
            case TypeCode.Int16:
            case TypeCode.UInt16: generator.Emit(OpCodes.Stelem_I2); break;
            case TypeCode.Int32:
            case TypeCode.UInt32: generator.Emit(OpCodes.Stelem_I4); break;
            case TypeCode.Int64:
            case TypeCode.UInt64: generator.Emit(OpCodes.Stelem_I8); break;
            case TypeCode.Single: generator.Emit(OpCodes.Stelem_R4); break;
            case TypeCode.Double: generator.Emit(OpCodes.Stelem_R8); break;
            default: generator.Emit(OpCodes.Stelem, targetItemType); break;
        }
    }

    internal static void EmitCall(this ILGenerator generator, MethodBase method)
    {
        switch (method)
        {
            case MethodInfo mi:
                generator.EmitCall(
                    method.IsStatic ? OpCodes.Call : OpCodes.Callvirt,
                    mi,
                    Type.EmptyTypes);
                break;

            case ConstructorInfo ci:
                generator.Emit(OpCodes.Newobj, ci);
                break;

            default: throw new NotImplementedException();
        }
    }

    internal static OpCode? AlternateComapreOpcodeToBranchOpcode(OpCode opCode)
    {
        if (OpCodes.Ceq.Value == opCode.Value)
            return OpCodes.Bne_Un;

        if (OpCodes.Clt.Value == opCode.Value)
            return OpCodes.Bge;

        if (OpCodes.Cgt.Value == opCode.Value)
            return OpCodes.Ble;

        if (OpCodes.Clt_Un.Value == opCode.Value)
            return OpCodes.Bge_Un;

        if (OpCodes.Cgt_Un.Value == opCode.Value)
            return OpCodes.Ble_Un;

        return null;
    }

    internal static void MarkLabel(this ILGenerator generator, LabelEmitNode labelEmitNode)
        => generator.MarkLabel(labelEmitNode.GetLabel(generator));

    internal static void Emit(this ILGenerator generator, OpCode opCode, LabelEmitNode labelEmitNode)
        => generator.Emit(opCode, labelEmitNode.GetLabel(generator));

    public static void AddChannelReading(Scope scope, List<IEmitNode> emitNodes)
    {
        var stateMachine = scope.Function!.StateMachine!;
        var channelType = emitNodes[^1].ResultType;

        if (channelType.GetGenericTypeDefinition() == typeof(Channel<>))
        {
            emitNodes.Add(new GetPropertyEmitNode(channelType.GetProperty(nameof(Channel<>.Reader))!));
            channelType = emitNodes[^1].ResultType;
        }
        else if (channelType.GetGenericTypeDefinition() != typeof(ChannelReader<>))
            throw new NotImplementedException();

        emitNodes.Add(new GetPropertyEmitNode(typeof(CancellationToken).GetProperty(nameof(CancellationToken.None), BindingFlags.Static | BindingFlags.Public)!));
        emitNodes.Add(new CallEmitNode(channelType.GetMethod(nameof(ChannelReader<>.ReadAsync))!));

        emitNodes.Add(new SuspendPointEmitNode(emitNodes[^1], scope));
    }
}
