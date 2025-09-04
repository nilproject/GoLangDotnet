
using System.Reflection;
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
        return _parser.Parse(v);
    }
}
