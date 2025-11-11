using System.Diagnostics;

namespace GoLang.StandardLibrary;

[GoLangPackage("time")]
public static class Time
{
    public static TimeSpan Millisecond => TimeSpan.FromMilliseconds(1);

    public static TimeSpan Second => TimeSpan.FromSeconds(1);

    public static void Sleep(TimeSpan time)
        => Thread.Sleep(time);
}
