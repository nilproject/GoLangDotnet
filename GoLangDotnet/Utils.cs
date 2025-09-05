using System.Diagnostics;
using NiL.PG;

namespace GoLangDotnet;

internal static class Utils
{
    public static IEnumerable<Parser.TreeNode> EnumerateExpressionList(Parser.TreeNode treeNode)
    {
        //if (treeNode.Children[1].FragmentName == "ExpressionList")
        //{
        //    yield return treeNode.Children[1].Children[0];
        //    treeNode = treeNode.Children[1];
        //}
        //else

        Debug.Assert(treeNode.Children[0].FragmentName == "Expression");

        yield return treeNode.Children[0];

        for (int i = 1; i < treeNode.Children.Count; i++)
        {
            if (treeNode.Children[i].FragmentName == "NextExpression")
                yield return treeNode.Children[i].Children[1];
        }
    }
}
