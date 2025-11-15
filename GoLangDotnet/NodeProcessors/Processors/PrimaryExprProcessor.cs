using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class PrimaryExprProcessor(ProcessorsRepository processors) : StatementProcessor
{
    public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    {
        if (treeNode.Children[0].FragmentName == "Operand")
        {
            switch (treeNode.Children[^1].Children[0].FragmentName)
            {
                case "Arguments":
                {
                    var entity = scope.ResolveEntity(treeNode.Children[0]);
                    var result = false;
                    switch (entity)
                    {
                        case FunctionContext function:
                        {
                            if (function.ReturnType.IsConstructedGenericType
                                && function.ReturnType.GetGenericTypeDefinition() == typeof(ValueTask<>))
                            {
                                if (scope.Function!.StateMachine is null)
                                {
                                    scope.Function.ReturnType = typeof(ValueTask<>).MakeGenericType(scope.Function.ReturnType);
                                    scope.Function.StateMachine ??= new();
                                    result = true;
                                }
                            }

                            break;
                        }

                        default: throw new InvalidOperationException("Non-callable entity");
                    }

                    result |= Utils
                        .EnumerateExpressionList(treeNode.Children[1].Children[0].Children[1])
                        .Aggregate(false, (x, y) => x | processors.Prepare(y, scope));

                    return result;
                }

                case "Literal": return processors.LiteralProcessor.Prepare(treeNode.Children[^1].Children[0], scope);

                case "identifier":
                {
                    return false;
                }

                case "Index":
                {
                    return processors.Prepare(treeNode.Children[1].Children[0].Children[1], scope);
                }

                default: throw new NotImplementedException();
            }
        }
        else
            throw new NotImplementedException();
    }

    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, Scope scope)
    {
        if (treeNode.Children[0].FragmentName == "Operand")
        {
            switch (treeNode.Children[^1].Children[0].FragmentName)
            {
                case "Arguments":
                {
                    var result = new List<IEmitNode>();
                    if (treeNode.Children.Length != 2)
                        throw new InvalidOperationException("Calling of function result is not allowed");

                    var prms = treeNode.Children[1].Children[0].Children.Length == 2
                        ? []
                        : Utils.EnumerateExpressionList(treeNode.Children[1].Children[0].Children[1]).ToArray();

                    var entity = scope.ResolveEntity(treeNode.Children[0]);

                    switch (entity)
                    {
                        case FunctionContext function:
                        {
                            Utils.AddArguments(processors, function, result, prms, scope);
                            result.Add(new CallEmitNode(function.ClrMethodInfo!));

                            if (function.ReturnType.IsConstructedGenericType
                                && function.ReturnType.GetGenericTypeDefinition() == typeof(ValueTask<>))
                            {
                                throw new NotImplementedException();
                            }

                            return result;
                        }

                        default: throw new InvalidOperationException("Non-callable entity");
                    }
                }

                case "Literal": return processors.LiteralProcessor.Build(treeNode.Children[^1].Children[0], scope);

                case "identifier":
                {
                    var entity = scope.ResolveEntity(treeNode.Children[^1]);

                    switch (entity)
                    {
                        case Variable variable: return [new LoadVariableEmitNode(variable)];
                        case Field field: return [new GetFieldEmitNode(field)];
                        default: throw new NotImplementedException();
                    }
                }

                case "Index":
                {
                    var result = new List<IEmitNode>();

                    var entity = scope.ResolveEntity(treeNode.Children[0]);

                    var indexProperty = null as PropertyInfo;
                    switch (entity)
                    {
                        case Variable variable:
                        {
                            result.Add(new LoadVariableEmitNode(variable));

                            //if (variable.Type == typeof(string))
                            indexProperty = variable.Type.GetProperties().FirstOrDefault(x => x.GetIndexParameters().Length > 0);
                            //else
                            if (indexProperty == null)
                                throw new NotImplementedException();
                            break;
                        }

                        default: throw new NotImplementedException();
                    }

                    result.AddRange(processors.Build(treeNode.Children[1].Children[0].Children[1], scope));

                    result.Add(new GetPropertyEmitNode(indexProperty!));

                    return result;
                }

                default: throw new NotImplementedException();
            }
        }
        else
            throw new NotImplementedException();
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
