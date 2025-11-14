using System.Text;

namespace GoLang.StandardLibrary;

[GoLangPackage("fmt")]
public static class FormattedIo
{
    public static (int n, Error? error) Print(params object[] a)
    {
        var str = string.Join(" ", a.Select(x =>
        {
            if (x is null)
                return null;

            switch (x)
            {
                case TimeSpan timeSpan:
                {
                    if (timeSpan == TimeSpan.Zero) return "0s";

                    if (timeSpan.TotalSeconds == 0)
                    {
                        if (timeSpan.TotalMilliseconds == 0)
                        {
                            if (timeSpan.TotalMicroseconds == 0)
                                return timeSpan.Nanoseconds + "ns";

                            return timeSpan.Microseconds + "µs";
                        }

                        return timeSpan.Milliseconds + "µs";
                    }

                    var result = new StringBuilder(timeSpan.ToString());

                    result[2] = 'h';
                    result[5] = 'm';
                    result.Append("s");

                    result.Replace("00h00m", "");
                    result.Replace("00h", "");

                    var start = 0;
                    while (result[start] == '0')
                        start++;

                    return result.ToString(start, result.Length - start);
                }

                default: return x;
            }
        }));
        Console.Write(str);
        return (Console.Out.Encoding.GetByteCount(str), null);
    }
}
