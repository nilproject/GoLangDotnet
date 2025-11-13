
using System.Reflection;
using System.Runtime.CompilerServices;
using NiL.PG;

namespace GoLangDotnet;

public class GoLangParser
{
    private static readonly NiL.PG.Parser _parser;

    static GoLangParser()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames().First(x => x.EndsWith("Parser.npg"));
        var code = new StreamReader(assembly.GetManifestResourceStream(resourceName)!).ReadToEnd();
        code = code.Trim();
        _parser = new(code);
    }

    public Parser.TreeNode Parse(string v)
    {
        if (v.Contains("//") || v.Contains("/*"))
            v = removeComments(v);

        return _parser.Parse(v).Single();
    }

    [SkipLocalsInit]
    private unsafe string removeComments(string str)
    {
        var buffer = str.Length < 0x10000 ? stackalloc char[str.Length] : new char[str.Length];

        for (int i = 0; i < str.Length;)
        {
            var pos = skipComment(str, i);

            if (i < pos)
            {
                do
                    buffer[i++] = ' ';
                while (i < pos);
                continue;
            }

            buffer[i] = str[i];
            i = pos + 1;
        }

        var result = buffer.ToString();
        return result;
    }

    private static int skipComment(string code, int index)
    {
        bool work;
        do
        {
            if (code.Length <= index)
                return index;

            work = false;
            if (code[index] == '/' && index + 1 < code.Length)
            {
                switch (code[index + 1])
                {
                    case '/':
                    {
                        index += 2;
                        while (index < code.Length && !IsLineTerminator(code[index]))
                            index++;

                        work = true;
                        break;
                    }
                    case '*':
                    {
                        index += 2;
                        while (index + 1 < code.Length && (code[index] != '*' || code[index + 1] != '/'))
                            index++;
                        if (index + 1 >= code.Length)
                            throw new InvalidOperationException("Unexpected end of source.");

                        index += 2;
                        work = true;
                        break;
                    }
                }
            }
        }
        while (work);

        return index;
    }

    internal static bool IsLineTerminator(char c)
    {
        return (c == '\u000A') || (c == '\u000D') || (c == '\u2028') || (c == '\u2029');
    }
}
