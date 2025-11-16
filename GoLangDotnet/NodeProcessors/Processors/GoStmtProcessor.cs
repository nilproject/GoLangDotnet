using System.Reflection;
using System.Reflection.Emit;
using GoLang.StandardLibrary;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class GoStmtProcessor(ProcessorsRepository processors) : StatementProcessor
{
    //public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    //{
    //    return Utils.EnumerateExpressionList(treeNode["Arguments"]!.Children[1]).Aggregate(false, (x, y) => x | processors.Prepare(y, scope));
    //}

    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        var functionIdentifier = treeNode.Children[1];

        while (functionIdentifier.Value[0] == '(')
        {
            functionIdentifier = functionIdentifier.Children.Length == 1 ? functionIdentifier.Children[0] : functionIdentifier.Children[1];
            if (functionIdentifier.FragmentName == "Expression" && functionIdentifier.Children.Length == 1)
                functionIdentifier = functionIdentifier.Children[0];
            if (functionIdentifier.FragmentName == "UnaryExpr" && functionIdentifier.Children.Length == 1)
                functionIdentifier = functionIdentifier.Children[0];
            if (functionIdentifier.FragmentName == "PrimaryExpr" && functionIdentifier.Children.Length == 1)
                functionIdentifier = functionIdentifier.Children[0];
        }

        var function = scope.ResolveEntity(functionIdentifier) as FunctionContext;
        if (function == null)
            throw new InvalidOperationException(treeNode.Children[1].Value + " is not a function");

        var arguments = Utils.EnumerateExpressionList(treeNode["Arguments"]!.Children[1]).ToArray();

        var result = new List<IEmitNode>();

        //var types = new Type[arguments.Length];
        //for (int i = 0; i < arguments.Length; i++)
        //{
        //    var arg = arguments[i];
        //    result.AddRange(processors.Build(arg, method));
        //    types[i] = result[^1].ResultType;
        //}

        var types = Utils.AddArguments(processors, function, result, arguments, scope);
        
        var tupleType = Utils.MakeTupleType(types);

        result.Add(new CallEmitNode(tupleType.GetConstructor(types)!));
        result.Add(new SingleOpcodeEmitNode(OpCodes.Ldc_I4, function.ClrMethodInfo));
        result.Add(new CallEmitNode(typeof(InternalFunctions).GetMethod(nameof(InternalFunctions.GoOperator))!));

        return result;
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
