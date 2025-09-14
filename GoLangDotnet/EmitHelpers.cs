using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;

namespace GoLangDotnet;

internal static class EmitHelpers
{
    private static readonly MethodInfo WCSTRtoString = new Func<IntPtr, string>(Marshal.PtrToStringUni).Method;
    private static readonly MethodInfo CSTRtoString = new Func<IntPtr, string>(Marshal.PtrToStringAnsi).Method;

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

    internal static Type EmitConvert(ILGenerator generator, Type source, Type dest, bool extensionOnly)
    {
        if (IsCompatible(source, dest))
            return source;

        if (source.IsValueType && dest == typeof(object))
        {
            generator.Emit(OpCodes.Box, source);
            return dest;
        }

        if (dest == typeof(string))
        {
            if (source == typeof(char*)) // wchar_t
            {
                generator.Emit(OpCodes.Call, WCSTRtoString);
                return typeof(string);
            }

            if (source == typeof(byte*)) // char
            {
                generator.Emit(OpCodes.Call, CSTRtoString);
                return typeof(string);
            }
        }

        var sourceTypeCode = Type.GetTypeCode(source);
        var destTypeCode = Type.GetTypeCode(dest);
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
                return source;

            if (sourceSize == destSize)
                return dest;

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

                return dest;
            }

            return dest;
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

    internal static int sizeOf(Type type)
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

    internal static void EmitPushConstant_I4(ILGenerator generator, int value)
    {
        switch (value)
        {
            case 0: generator.Emit(OpCodes.Ldc_I4_0); break;
            case 1: generator.Emit(OpCodes.Ldc_I4_1); break;
            case 2: generator.Emit(OpCodes.Ldc_I4_2); break;
            case 3: generator.Emit(OpCodes.Ldc_I4_3); break;
            case 4: generator.Emit(OpCodes.Ldc_I4_4); break;
            case 5: generator.Emit(OpCodes.Ldc_I4_5); break;
            case 6: generator.Emit(OpCodes.Ldc_I4_6); break;
            case 7: generator.Emit(OpCodes.Ldc_I4_7); break;
            case 8: generator.Emit(OpCodes.Ldc_I4_8); break;
            default: generator.Emit(value < 256 ? OpCodes.Ldc_I4_S : OpCodes.Ldc_I4, value); break;
        }
    }

    internal static void EmitLoadVar(ILGenerator generator, LocalBuilder variable)
    {
        switch (variable.LocalIndex)
        {
            case 0: generator.Emit(OpCodes.Ldloc_0); break;
            case 1: generator.Emit(OpCodes.Ldloc_1); break;
            case 2: generator.Emit(OpCodes.Ldloc_2); break;
            case 3: generator.Emit(OpCodes.Ldloc_3); break;
            default: generator.Emit(OpCodes.Ldloc, variable); break;
        }
    }

    internal static void EmitLoadArg(ILGenerator generator, ParameterInfo parameter)
    {
        switch (parameter.Position)
        {
            case 0: generator.Emit(OpCodes.Ldarg_0); break;
            case 1: generator.Emit(OpCodes.Ldarg_1); break;
            case 2: generator.Emit(OpCodes.Ldarg_2); break;
            case 3: generator.Emit(OpCodes.Ldarg_3); break;
            default: generator.Emit(OpCodes.Ldarg, parameter.Position); break;
        }
    }

    internal static void EmitStoreArrayElem(ILGenerator generator, Type targetItemType)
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
}
