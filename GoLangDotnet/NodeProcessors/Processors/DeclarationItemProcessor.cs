using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class DeclarationProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    private enum DeclType
    {
        Variable,
        Const,
        Type,
    }

    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext function)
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

                var scope = scopesManager.Scope;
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

                    result.AddRange(processors.Build(expr, function));

                    var variable = new Variable(ident.Value, result[^1].ResultType, function);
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
