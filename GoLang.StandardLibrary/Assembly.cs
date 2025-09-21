// base
using System.Collections;
using System.Runtime.CompilerServices;
using GoLang.StandardLibrary;

[assembly: TypeForwardedTo(typeof(object))]
[assembly: TypeForwardedTo(typeof(void))]
[assembly: TypeForwardedTo(typeof(ValueType))]
[assembly: TypeForwardedTo(typeof(Nullable))]
[assembly: TypeForwardedTo(typeof(Nullable<>))]
[assembly: TypeForwardedTo(typeof(IEnumerator<>))]
[assembly: TypeForwardedTo(typeof(IEnumerable<>))]
[assembly: TypeForwardedTo(typeof(IEnumerator))]
[assembly: TypeForwardedTo(typeof(IEnumerable))]
[assembly: TypeForwardedTo(typeof(IDisposable))]

// tuples
[assembly: TypeForwardedTo(typeof(Tuple<>))]
[assembly: TypeForwardedTo(typeof(Tuple<,>))]
[assembly: TypeForwardedTo(typeof(Tuple<,,>))]
[assembly: TypeForwardedTo(typeof(Tuple<,,,>))]
[assembly: TypeForwardedTo(typeof(Tuple<,,,,>))]
[assembly: TypeForwardedTo(typeof(Tuple<,,,,,>))]
[assembly: TypeForwardedTo(typeof(Tuple<,,,,,,>))]
[assembly: TypeForwardedTo(typeof(Tuple<,,,,,,,>))]
[assembly: TypeForwardedTo(typeof(ValueTuple<>))]
[assembly: TypeForwardedTo(typeof(ValueTuple<,>))]
[assembly: TypeForwardedTo(typeof(ValueTuple<,,>))]
[assembly: TypeForwardedTo(typeof(ValueTuple<,,,>))]
[assembly: TypeForwardedTo(typeof(ValueTuple<,,,,>))]
[assembly: TypeForwardedTo(typeof(ValueTuple<,,,,,>))]
[assembly: TypeForwardedTo(typeof(ValueTuple<,,,,,,>))]
[assembly: TypeForwardedTo(typeof(ValueTuple<,,,,,,,>))]

// numerics
[assembly: TypeForwardedTo(typeof(nint))]
[assembly: TypeForwardedTo(typeof(byte))]
[assembly: TypeForwardedTo(typeof(sbyte))]
[assembly: TypeForwardedTo(typeof(ushort))]
[assembly: TypeForwardedTo(typeof(char))]
[assembly: TypeForwardedTo(typeof(short))]
[assembly: TypeForwardedTo(typeof(uint))]
[assembly: TypeForwardedTo(typeof(int))]
[assembly: TypeForwardedTo(typeof(ulong))]
[assembly: TypeForwardedTo(typeof(long))]
[assembly: TypeForwardedTo(typeof(float))]
[assembly: TypeForwardedTo(typeof(double))]
[assembly: TypeForwardedTo(typeof(decimal))]

// string
[assembly: TypeForwardedTo(typeof(string))]

// boolean
[assembly: TypeForwardedTo(typeof(bool))]

[assembly: InternalsVisibleTo("GoLangDotnet")]