using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class ShortVarDeclProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext function)
    {
        var identifiers = Utils.EnumerateIdentifiers(treeNode.Children[0]).ToList();
        var expressions = Utils.EnumerateExpressionList(treeNode.Children[2]).ToList();

        if (identifiers.Count != expressions.Count)
            throw new InvalidOperationException("Mismatch numbers of identifiers and expressions");

        var scope = scopesManager.Scope;
        for (int i = 0; i < identifiers.Count; i++)
        {
            var ident = identifiers[i];
            if (scope.Entities.ContainsKey(ident.Value))
                throw new InvalidOperationException("Variable redifinition");
        }

        var result = new List<IEmitNode>();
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

        return result;
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
