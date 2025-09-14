using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class PrimaryExprProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method)
    {
        var result = new List<IEmitNode>();

        if (treeNode.Children[0].FragmentName == "Operand")
        {
            var methodBuilder = method.ClrMethodInfo as MethodBuilder;
            switch (treeNode.Children[^1].Children[0].FragmentName)
            {
                case "Arguments":
                {
                    if (treeNode.Children.Count != 2)
                        throw new InvalidOperationException("Calling of function result is not allowed");

                    var prms = treeNode.Children[1].Children[0].Children.Count == 2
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
                                if (parameters[^1].ParameterType.HasElementType && parameters[^1].GetCustomAttribute<ParamArrayAttribute>() != null)
                                {
                                    var restParamElementType = parameters[^1].ParameterType.GetElementType()!;
                                    for (var i = 0; i < prms.Length; i++)
                                    {
                                        if (i < parameters.Length - 1)
                                        {
                                            processors.Build(prms[i], method);
                                        }
                                        else
                                        {
                                            if (i == parameters.Length - 1)
                                                result.Add(new NewArrayEmitNode(restParamElementType, prms.Length - i));

                                            //generator.Emit(OpCodes.Dup);
                                            //EmitHelpers.EmitPushConstant_I4(generator, i - (parameters.Length - 1));

                                            result.Add(new SetArrayValueEmitNode(
                                                true,
                                                processors.Build(prms[i], method).ToArray(),
                                                [new Constant(i - (parameters.Length - 1))]));

                                            //processors.Build(prms[i], method);

                                            //EmitHelpers.EmitStoreArrayElem(generator, restParamElementType);
                                        }
                                    }
                                }
                                else
                                {
                                    for (var i = 0; i < prms.Length; i++)
                                        processors.Build(prms[i], method);
                                }
                            }

                            result.Add(new DelegatedEmitNode(generator =>
                            {
                                if (function.ClrMethodInfo.IsStatic)
                                    generator.EmitCall(OpCodes.Call, function.ClrMethodInfo!, null);
                                else
                                    generator.EmitCall(OpCodes.Callvirt, function.ClrMethodInfo!, null);
                            }, function.ClrMethodInfo.ReturnType));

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
                        case Variable variable:
                        {
                            return [new DelegatedEmitNode(generator =>
                            {
                                if (variable.ClrLocalVariableInfo != null)
                                {
                                    //return [new DelegatedEmitNode(
                                    //            generator => EmitHelpers.EmitLoadVar(generator, variable.ClrLocalVariableInfo), 
                                    //            variable.ClrLocalVariableInfo.LocalType)];

                                    EmitHelpers.EmitLoadVar(generator, variable.ClrLocalVariableInfo);

                                    //if (expectedValueType != null && variable.ClrLocalVariableInfo.LocalType != expectedValueType)
                                    //    EmitHelpers.EmitConvert(generator, variable.ClrLocalVariableInfo.LocalType, expectedValueType, true);

                                    //return variable.ClrLocalVariableInfo.LocalType;
                                }
                                else if (variable.ClrParameterInfo != null)
                                {
                                    //return [new DelegatedEmitNode(
                                    //            generator => EmitHelpers.EmitLoadArg(generator, variable.ClrParameterInfo),
                                    //            variable.ClrParameterInfo.ParameterType)];

                                    EmitHelpers.EmitLoadArg(generator, variable.ClrParameterInfo);

                                    //if (expectedValueType != null && variable.ClrParameterInfo.ParameterType != expectedValueType)
                                    //    EmitHelpers.EmitConvert(generator, variable.ClrParameterInfo.ParameterType, expectedValueType, true);

                                    //return variable.ClrParameterInfo.ParameterType;
                                }
                                else
                                    throw new NotImplementedException();
                            }, variable.Type)];
                        }

                        default: throw new NotImplementedException();
                    }
                }

                default: throw new NotImplementedException();
            }
        }
        else
            throw new NotImplementedException();
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
