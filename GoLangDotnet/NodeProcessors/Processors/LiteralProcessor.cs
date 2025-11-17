using GoLang.StandardLibrary;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class LiteralProcessor(ProcessorsRepository processors) : StatementProcessor
{
    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        switch (treeNode.Children[0].FragmentName)
        {
            case "BasicLit":
            {
                switch (treeNode.Children[0].Children[0].FragmentName)
                {
                    case "string_lit":
                    {
                        var (value, _, _) = StringConversions.Unquote(treeNode.Children[0].Children[0].Value, true);
                        return [new Constant(value)];
                    }

                    case "int_lit":
                    {
                        switch (treeNode.Children[0].Children[0].Children[0].FragmentName)
                        {
                            case "decimal_lit":
                            {
                                var value = int.Parse(treeNode.Value);
                                return [new Constant(value)];
                            }

                            default: throw new NotImplementedException();
                        }
                    }

                    default: throw new NotImplementedException();
                }
            }
            default: throw new NotImplementedException();
        }
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
