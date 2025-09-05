using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace GoLang.StandardLibrary;

[GoLangPackage("strconv")]
public class StringConversions
{
    private const string ErrSyntax = "invalid syntax";

    public static (string? str, Error? error) Unquote(string str)
    {
        var (@out, rem, err) = Unquote(str, true);
        if (rem.Length > 0)
            return ("", ErrSyntax);

        return (@out, err);
    }

    public static string Itoa(int i) => i.ToString(CultureInfo.InvariantCulture);

    public static (string @out, string? rem, Error? error) Unquote(string @in, bool unescape)
    {
        if (@in is null or "" || @in.Length < 2)
            return ("", @in, null);

        var quote = @in[0];
        var end = @in.IndexOf(quote, 1);

        if (end == -1)
            return ("", @in, ErrSyntax);

        var @out = "";
        var rem = "";
        switch (quote)
        {
            case '`':
            {
                if (!unescape)
                {
                    return (@in[0..(end + 1)], @in[(end + 1)..], null);
                }

                if (@in.IndexOf('\r', 1, end) == -1)
                {
                    @out = @in[1..end];
                    return (@out, @in[(end + 1)..], null);
                }

                var buf = new StringBuilder();
                for (int i = 0; i < @in.Length; i++)
                {
                    if (@in[i] != '\r')
                        buf.Append(@in[i]);
                }

                return (buf.ToString(), @in, null);
            }

            case '\'':
            case '"':
            {
                try
                {
                    if (@in.IndexOf('\\', 1, end - 1) == -1 && @in.IndexOf('\n', 1, end - 1) == -1)
                    {
                        //var count = Encoding.UTF8.GetByteCount(@in, 1, end - 1);

                        //if (quote is '\'' && count != 1)
                        //    return ("", @in, ErrSyntax);

                        @out = @in[1..end];
                        return (@out, @in[(end + 1)..], null);
                    }

                    @out = Regex.Unescape(@in[1..end]);

                    if (quote is '\'' && @out.Length != 1)
                        return ("", @in, ErrSyntax);

                    return (@out, @in[(end + 1)..], null);
                }
                catch
                {
                    return ("", @in, ErrSyntax);
                }
            }

            default:
                return ("", @in, ErrSyntax);
        }
    }
}
