using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using GoLangDotnet.Emitting;
using NiL.PG;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class PrimaryExprProcessor(ProcessorsRepository processors) : StatementProcessor
{
    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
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

                    if (treeNode.Children[1].Children[0].Children[1].FragmentName is "Type")
                    {
                        var typeDesc = treeNode.Children[1].Children[0].Children[1];
                        var prms = treeNode.Children[1].Children[0].Children.Length == 3
                            ? []
                            : treeNode.Children[1].Children[0].Children
                                .Skip(2)
                                .Where(static x => x.Children.Length > 1)
                                .Select(static x => x.Children[1])
                                .ToArray();

                        if (treeNode.Children[0].Value is not "make")
                            throw new NotImplementedException();

                        var type = (Type)scope.ResolveEntity(typeDesc)!;

                        var ctors = type.GetConstructors();
                        if (ctors.Length == 0)
                        {
                            if (type.IsConstructedGenericType && type.GetGenericTypeDefinition() == typeof(Channel<>))
                            {
                                if (prms.Length == 0)
                                {
                                    var method = typeof(Channel).GetMethod(nameof(Channel.CreateUnbounded), Type.EmptyTypes)!.MakeGenericMethod(type.GetGenericArguments());
                                    result.Add(new CallEmitNode(method));
                                }
                                else
                                {
                                    if (prms.Length != 1)
                                        throw new InvalidOperationException();

                                    var method = typeof(Channel).GetMethod(nameof(Channel.CreateBounded), [typeof(int)])!.MakeGenericMethod(type.GetGenericArguments());

                                    Utils.AddArguments(
                                        processors,
                                        [.. method.GetParameters().Select(x => new ParameterItem(x.Name, x.ParameterType, false))],
                                        result,
                                        prms,
                                        scope,
                                        method.Name);

                                    result.Add(new CallEmitNode(method));
                                }
                            }
                            else
                                throw new NotImplementedException();
                        }
                        else
                            throw new NotImplementedException();
                    }
                    else
                    {
                        var prms = treeNode.Children[1].Children[0].Children.Length == 2
                            ? []
                            : Utils.EnumerateExpressionList(treeNode.Children[1].Children[0].Children[1]).ToArray();

                        var entity = scope.ResolveEntity(treeNode.Children[0]);

                        switch (entity)
                        {
                            case FunctionContext function:
                            {
                                Utils.AddArguments(processors, function.Parameters, result, prms, scope, function.Name);
                                result.Add(new CallEmitNode(function));
                                break;
                            }

                            default: throw new InvalidOperationException("Non-callable entity");
                        }

                        result.Add(new SuspendPointEmitNode(result[^1], scope));
                    }

                    return result;
                }

                case "Literal": return processors.LiteralProcessor.BuildEmitNodes(treeNode.Children[^1].Children[0], scope);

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

                    result.AddRange(processors.BuildEmitNodes(treeNode.Children[1].Children[0].Children[1], scope));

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
