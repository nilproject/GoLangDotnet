namespace GoLang.StandardLibrary;

[GoLangPackage("fmt")]
public static class FormattedIo
{
    public static (int n, Error? error) Print(params object[] a)
    {
        var str = string.Join(" ", a);
        Console.Write(str);
        return (Console.Out.Encoding.GetByteCount(str), null);
    }
}
