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
                            var parameters = function.ClrMethodInfo!.GetParameters();

                            if (parameters.Length > 0)
                            {
                                if (parameters[^1].ParameterType.HasElementType
                                    && (parameters[^1].Member is not null && parameters[^1].GetCustomAttribute<ParamArrayAttribute>() != null
                                        || (function.ClrMethodInfo.Attributes & (MethodAttributes)(1 << 30)) != 0))
                                {
                                    var restParamElementType = parameters[^1].ParameterType.GetElementType()!;
                                    for (var i = 0; i < prms.Length; i++)
                                    {
                                        if (i < parameters.Length - 1)
                                        {
                                            result.AddRange(processors.Build(prms[i], method));
                                            if (result[^1].ResultType?.GetInterfaces().Contains(typeof(ITuple)) is true)
                                            {
                                                if (prms.Length != 1)
                                                    throw new InvalidOperationException("Multiple value in single value context");

                                                throw new NotImplementedException();
                                            }
                                        }
                                        else
                                        {
                                            if (i == parameters.Length - 1)
                                                result.Add(new NewArrayEmitNode(restParamElementType, prms.Length - i));

                                            result.Add(new SingleOpcodeEmitNode(OpCodes.Dup));
                                            result.Add(new Constant(i - (parameters.Length - 1)));
                                            result.AddRange(processors.Build(prms[i], method));

                                            if (restParamElementType != result[^1].ResultType)
                                                result.AddRange(new ConvertEmitNode(result[^1].ResultType, restParamElementType));

                                            result.Add(new StoreArrayValueEmitNode(restParamElementType));
                                        }
                                    }

                                    if (prms.Length < parameters.Length - 1)
                                        throw new InvalidOperationException("Not enought arguments for function \"" + function.Name + "\"");
                                    else if (prms.Length == parameters.Length - 1)
                                        result.Add(new NewArrayEmitNode(restParamElementType, 0));
                                }
                                else
                                {
                                    for (var i = 0; i < prms.Length; i++)
                                    {
                                        result.AddRange(processors.Build(prms[i], method));
                                        if (result[^1].ResultType?.GetInterfaces().Contains(typeof(ITuple)) is true)
                                        {
                                            if (prms.Length != 1)
                                                throw new InvalidOperationException("Multiple value in single value context");

                                            if (result[^1].ResultType.IsValueType)
                                            {
                                                var fields = result[^1].ResultType.GetFields();
                                                if (fields.Length != parameters.Length)
                                                    throw new InvalidOperationException("Mismatch numbers of values");

                                                result.Add(new UnpackTupleEmitNode(result[^1].ResultType!, [.. parameters.Select(x => x.ParameterType)]));
                                            }
                                            else
                                            {
                                                var props = result[^1].ResultType.GetProperties();
                                                if (props.Length != parameters.Length)
                                                    throw new InvalidOperationException("Mismatch numbers of values");

                                                result.Add(new UnpackTupleEmitNode(result[^1].ResultType!, [.. parameters.Select(x => x.ParameterType)]));
                                            }
                                        }
                                    }
                                }
                            }

                            result.Add(new CallEmitNode(function.ClrMethodInfo!));

                            return result;
                        }

                        default: throw new InvalidOperationException("Non-callable entity");
                    }
                }

                case "Literal": return processors.LiteralProcessor.Build(treeNode.Children[^1].Children[0], method);

                case "identifier":
                {
                    var entity = scopesManager.ResolveEntity(treeNode.Children[^1].Children[0]);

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
