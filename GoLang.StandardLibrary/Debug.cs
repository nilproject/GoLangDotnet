using System.Diagnostics;

namespace GoLang.StandardLibrary;

[GoLangPackage("debug")]
public static class Debug
{
    public static void Break() => Debugger.Break();
}
