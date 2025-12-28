using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace GoLang.StandardLibrary;

#pragma warning disable IDE1006 // Стили именования
public static class BuiltIns
{
    public static readonly Type @string = typeof(string);
    public static readonly Type @int = typeof(int);

    public static void close<TWrite, TRead>(Channel<TWrite, TRead> channel) => channel.Writer.Complete();
}
#pragma warning restore IDE1006 // Стили именования
