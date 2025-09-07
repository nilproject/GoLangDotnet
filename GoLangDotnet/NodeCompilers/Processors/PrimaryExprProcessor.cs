using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal class PrimaryExprProcessor : StatementProcessor
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        ScopesManager entityResolver,
        ProcessorsRepository builders,
        Type? expectedValueType)
    {
        if (treeNode.Children[0].FragmentName == "Operand")
        {
            switch (treeNode.Children[^1].Children[0].FragmentName)
            {
                case "Arguments":
                {
                    if (treeNode.Children.Count != 2)
                        throw new InvalidOperationException("Calling of function result is not allowed");

                    var prms = treeNode.Children[1].Children[0].Children.Count == 2 
                        ? [] 
                        : Utils.EnumerateExpressionList(treeNode.Children[1].Children[0].Children[1]).ToArray();

                    var entity = entityResolver.ResolveEntity(treeNode.Children[0]);

                    switch (entity)
                    {
                        case FunctionContext function:
                        {
                            var methodBuilder = method.ClrMethodInfo as MethodBuilder;
                            var generator = methodBuilder!.GetILGenerator();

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
                                            builders.Build(prms[i], method, entityResolver, parameters[i].ParameterType);
                                        }
                                        else
                                        {
                                            if (i == parameters.Length - 1)
                                            {
                                                EmitHelpers.EmitPushConstant_I4(generator, prms.Length - i);
                                                generator.Emit(OpCodes.Newarr, restParamElementType);
                                            }

                                            generator.Emit(OpCodes.Dup);
                                            EmitHelpers.EmitPushConstant_I4(generator, i - (parameters.Length - 1));

                                            builders.Build(prms[i], method, entityResolver, restParamElementType);

                                            EmitHelpers.EmitStoreArrayElem(generator, restParamElementType);
                                        }
                                    }
                                }
                                else
                                {
                                    for (var i = 0; i < prms.Length; i++)
                                        builders.Build(prms[i], method, entityResolver, parameters[i].ParameterType);
                                }
                            }

                            if (function.ClrMethodInfo.IsStatic)
                                generator.EmitCall(OpCodes.Call, function.ClrMethodInfo!, null);
                            else
                                generator.EmitCall(OpCodes.Callvirt, function.ClrMethodInfo!, null);
                            return function.ClrMethodInfo.ReturnType;
                        }

                        default: throw new InvalidOperationException("Non-callable entity");
                    }
                }

                case "Literal": return builders.Build(treeNode.Children[^1].Children[0], method, entityResolver, expectedValueType);

                case "identifier":
                {
                    var entity = entityResolver.ResolveEntity(treeNode.Children[^1].Children[0]);

                    goto default;
                }

                default: throw new NotImplementedException();
            }
        }
        else
            throw new NotImplementedException();
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
