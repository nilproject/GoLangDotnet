using System.Diagnostics;
using System.Reflection;
using NiL.PG;

namespace GoLangDotnet;

internal static class Utils
{
    public static IEnumerable<Parser.TreeNode> EnumerateExpressionList(Parser.TreeNode treeNode)
    {
        Debug.Assert(treeNode.Children[0].FragmentName == "Expression");

        yield return treeNode.Children[0];

        for (int i = 1; i < treeNode.Children.Length; i++)
        {
            if (treeNode.Children[i].FragmentName == "NextExpression")
                yield return treeNode.Children[i].Children[1];
        }
    }

    public static IEnumerable<ParameterListItem> EnumerateParametersList(
        Parser.TreeNode treeNode,
        ScopesManager? scopesManager)
    {
        return treeNode
                .Enumerate("[ParameterList]\\[ParameterDecl]")
                .SelectMany(x =>
                {
                    var type = scopesManager is not null
                        ? scopesManager.ResolveEntity(x["Type"]!)!
                        : ScopesManager.ResolveEntity(x["Type"]!, null)!;

                    var prms = EnumerateIdentifiers(x["[IdentifierList]"]!)
                        .Select(identifier => new ParameterListItem(identifier.Value, (TypeInfo)type, x.Children[1].Value == "..."));

                    return prms;
                });
    }

    public static IEnumerable<Parser.TreeNode> EnumerateIdentifiers(Parser.TreeNode astNode)
    {
        return astNode.Enumerate("[identifier]", "[NextIdentifier]\\[identifier]");
    }

    public static Type MakeTupleType(ParameterListItem[] prms)
    {
        switch (prms.Length)
        {
            case 1: return prms[0].Type;
            case 2: return typeof(ValueTuple<,>).MakeGenericType(prms[0].Type, prms[1].Type);
            case 3: return typeof(ValueTuple<,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type);
            case 4: return typeof(ValueTuple<,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type);
            case 5: return typeof(ValueTuple<,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type);
            case 6: return typeof(ValueTuple<,,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type, prms[5].Type);
            case 7: return typeof(ValueTuple<,,,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type, prms[5].Type, prms[6].Type);
            case 8: return typeof(ValueTuple<,,,,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type, prms[5].Type, prms[6].Type, prms[7].Type);
            default: throw new NotSupportedException("Tuples with more than 8 parameters not supported");
        }
    }
}
