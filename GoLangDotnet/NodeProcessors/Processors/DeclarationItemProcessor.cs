using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class DeclarationProcessor(ProcessorsRepository processors) : StatementProcessor
{
    private enum DeclType
    {
        Variable,
        Const,
        Type,
    }

    //public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    //{
    //    IEnumerable<Parser.TreeNode> declarations;
    //    if (treeNode.FragmentName is "Declaration")
    //    {
    //        treeNode = treeNode.Children[0];
    //        declarations = treeNode.Children.Skip(1);
    //    }
    //    else
    //    {
    //        declarations = [treeNode];
    //    }

    //    var result = false;

    //    foreach (var decl in declarations)
    //    {
    //        result |= Utils.EnumerateExpressionList(decl.Children[2]).Aggregate(false, (x, y) => x | processors.Prepare(y, scope));
    //    }

    //    return result;
    //}

    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        var declType = DeclType.Variable;
        IEnumerable<Parser.TreeNode> declarations;
        if (treeNode.FragmentName is "Declaration")
        {
            treeNode = treeNode.Children[0];
            declType = treeNode.FragmentName switch
            {
                "VarDecl" => DeclType.Variable,
                "ConstDecl" => DeclType.Const,
                "TypeDecl" => DeclType.Type,
                _ => throw new ArgumentException()
            };

            declarations = treeNode.Children.Skip(1);
        }
        else
        {
            declarations = [treeNode];
        }

        var result = new List<IEmitNode>();

        foreach (var decl in declarations)
        {
            if (declType is DeclType.Type)
            {
                throw new NotImplementedException();
            }
            else
            {
                var identifiers = Utils.EnumerateIdentifiers(decl.Children[0]).ToList();
                var expressions = Utils.EnumerateExpressionList(decl.Children[2]).ToList();

                if (identifiers.Count != expressions.Count)
                    throw new InvalidOperationException("Mismatch numbers of identifiers and expressions");

                for (int i = 0; i < identifiers.Count; i++)
                {
                    var ident = identifiers[i];
                    if (scope.Entities.ContainsKey(ident.Value))
                        throw new InvalidOperationException("Variable redifinition");
                }

                var variables = new Variable[identifiers.Count];
                for (int i = 0; i < identifiers.Count; i++)
                {
                    var ident = identifiers[i];
                    var expr = expressions[i];

                    result.AddRange(processors.BuildEmitNodes(expr, scope));

                    var variable = new Variable(ident.Value, result[^1].ResultType, scope);
                    variables[i] = variable;

                    result.Add(new StoreVariableEmitNode(variable));
                }

                for (int i = 0; i < variables.Length; i++)
                {
                    scope.Entities.Add(variables[i].Name, variables[i]);
                }
            }
        }

        return result;
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
