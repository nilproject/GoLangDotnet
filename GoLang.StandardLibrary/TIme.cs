using System.Diagnostics;

namespace GoLang.StandardLibrary;

[GoLangPackage("time")]
public static class Time
{
    public static int Millisecond => 1;

    public static void Sleep(int time)
        => Thread.Sleep(time);
}
