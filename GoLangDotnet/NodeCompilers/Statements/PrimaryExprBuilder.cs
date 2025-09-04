using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Security.AccessControl;
using GoLang.StandardLibrary;
using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal class PrimaryExprBuilder : StatementBuilder
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        List<Dictionary<string, Variable>?> scopeStack,
        BuildersRepository builders,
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

                    var prms = extractArguments(treeNode.Children[1].Children[0]).ToArray();

                    var entity = getEntity(treeNode.Children[0], scopeStack, method.File ?? throw new InvalidOperationException("Orphan method"));

                    switch (entity)
                    {
                        case FunctionContext function:
                        {
                            var methodBuilder = method.ClrMethodInfo as MethodBuilder;
                            var generator = methodBuilder!.GetILGenerator();

                            var parameters = function.ClrMethodInfo!.GetParameters();

                            if (parameters[^1].ParameterType.HasElementType && parameters[^1].GetCustomAttribute<ParamArrayAttribute>() != null)
                            {
                                var restParamElementType = parameters[^1].ParameterType.GetElementType()!;
                                for (var i = 0; i < prms.Length; i++)
                                {
                                    if (i < parameters.Length - 1)
                                    {
                                        builders.Build(prms[i], method, scopeStack, parameters[i].ParameterType);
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

                                        builders.Build(prms[i], method, scopeStack, restParamElementType);

                                        EmitHelpers.EmitStoreArrayElem(generator, restParamElementType);
                                    }
                                }
                            }
                            else
                            {
                                for (var i = 0; i < prms.Length; i++)
                                    builders.Build(prms[i], method, scopeStack, parameters[i].ParameterType);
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

                case "Literal": return builders.Build(treeNode.Children[^1].Children[0], method, scopeStack, expectedValueType);
                default: throw new NotImplementedException();
            }
        }
        else
            throw new NotImplementedException();
    }

    private object? getEntity(Parser.TreeNode identifier, List<Dictionary<string, Variable>?> scopeStack, FileContext fileContext)
    {
        object? entity = null;

        for (var i = scopeStack.Count - 1; i >= 0; i--)
        {
            if (scopeStack[i]?.TryGetValue(identifier.Children[0].Value, out var variable) is true)
            {
                entity = variable;
                break;
            }

            if (i == 0)
            {
                if (fileContext.Package.Functions.TryGetValue(identifier.Children[0].Value, out var function) is true)
                {
                    entity = function;
                    break;
                }

                if (fileContext.Imports.TryGetValue(identifier.Children[0].Value, out var importedPackage) is true)
                {
                    entity = importedPackage;
                    break;
                }
            }
        }

        if (entity is null)
            return null;

        const BindingFlags bindingFlags = BindingFlags.Static | BindingFlags.Public;

        for (var ci = 1; ci < identifier.Children.Count; ci++)
        {
            if (identifier.Children[ci].FragmentName != "QualifiedIdent")
                break;

            var key = identifier.Children[ci].Children[1].Value;

            switch (entity)
            {
                case TypeInfo typeInfo:
                {
                    entity = typeInfo.GetProperty(key, bindingFlags)
                          ?? typeInfo.GetField(key, bindingFlags)
                          ?? typeInfo.GetNestedType(key, bindingFlags)
                          ?? typeInfo.GetMethods(bindingFlags).Where(x => x.Name == key || x.GetCustomAttribute<GoLangAliasAttribute>()?.Alias == key).ToArray() as object;
                    break;
                }

                case PackageContext package:
                {
                    entity = (package.Variables.TryGetValue(key, out var variable) ? variable : null)
                          ?? (package.Types.TryGetValue(key, out var type) ? type : null)
                          ?? (package.Functions.TryGetValue(key, out var function) ? function : null as object);
                    break;
                }

                default: throw new NotImplementedException();
            }
        }

        return entity;
    }

    private IEnumerable<Parser.TreeNode> extractArguments(Parser.TreeNode treeNode)
    {
        if (treeNode.Children[1].FragmentName == "ExpressionList")
        {
            yield return treeNode.Children[1].Children[0];
            treeNode = treeNode.Children[1];
        }

        for (int i = 1; i < treeNode.Children.Count; i++)
        {
            if (treeNode.Children[i].FragmentName == "NextExpression")
                yield return treeNode.Children[i].Children[1];
        }
    }
}
