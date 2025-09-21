using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class PrimaryExprProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method)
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

                    var entity = scopesManager.ResolveEntity(treeNode.Children[0]);

                    switch (entity)
                    {
                        case FunctionContext function:
                        {
                            Utils.AddArguments(processors, function, result, prms, method);
                            result.Add(new CallEmitNode(function.ClrMethodInfo!));

                            return result;
                        }

                        default: throw new InvalidOperationException("Non-callable entity");
                    }
                }

                case "Literal": return processors.LiteralProcessor.Build(treeNode.Children[^1].Children[0], method);

                case "identifier":
                {
                    var entity = scopesManager.ResolveEntity(treeNode.Children[^1]);

                    switch (entity)
                    {
                        case Variable variable: return [new LoadVariableEmitNode(variable)];
                        default: throw new NotImplementedException();
                    }
                }

                case "Index":
                {
                    var result = new List<IEmitNode>();

                    var entity = scopesManager.ResolveEntity(treeNode.Children[0]);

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

                    result.AddRange(processors.Build(treeNode.Children[1].Children[0].Children[1], method));

                    result.Add(new PropertyEmitNode(indexProperty!, PropertyEmitMode.Get));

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
