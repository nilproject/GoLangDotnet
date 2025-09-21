using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using GoLangDotnet.Emitting;
using GoLangDotnet.NodeProcessors;
using NiL.PG;

namespace GoLangDotnet;

internal static class Utils
{
    public static IEnumerable<Parser.TreeNode> EnumerateExpressionList(Parser.TreeNode treeNode)
    {
        Debug.Assert(treeNode.Children[0].FragmentName == "Expression");

        yield return treeNode.Children[0];

        for (int i = 1; i < treeNode.Children.Length; i++)
        {
            if (treeNode.Children[i].FragmentName == "NextExpression")
                yield return treeNode.Children[i].Children[1];
        }
    }

    public static IEnumerable<ParameterListItem> EnumerateParametersList(
        Parser.TreeNode treeNode,
        ScopesManager? scopesManager)
    {
        return treeNode
                .Enumerate("[ParameterList]\\[ParameterDecl]")
                .SelectMany(x =>
                {
                    var type = scopesManager is not null
                        ? scopesManager.ResolveEntity(x["Type"]!)!
                        : ScopesManager.ResolveEntity(x["Type"]!, null)!;

                    var prms = EnumerateIdentifiers(x["[IdentifierList]"]!)
                        .Select(identifier => new ParameterListItem(identifier.Value, (TypeInfo)type, x.Children[1].Value == "..."));

                    return prms;
                });
    }

    public static IEnumerable<Parser.TreeNode> EnumerateIdentifiers(Parser.TreeNode astNode)
    {
        return astNode.Enumerate("[identifier]", "[NextIdentifier]\\[identifier]");
    }

    public static Type MakeTupleType(ParameterListItem[] prms)
    {
        switch (prms.Length)
        {
            case 1: return prms[0].Type;
            case 2: return typeof(ValueTuple<,>).MakeGenericType(prms[0].Type, prms[1].Type);
            case 3: return typeof(ValueTuple<,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type);
            case 4: return typeof(ValueTuple<,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type);
            case 5: return typeof(ValueTuple<,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type);
            case 6: return typeof(ValueTuple<,,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type, prms[5].Type);
            case 7: return typeof(ValueTuple<,,,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type, prms[5].Type, prms[6].Type);
            case 8: return typeof(ValueTuple<,,,,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type, prms[5].Type, prms[6].Type, prms[7].Type);
            default: throw new NotSupportedException("Tuples with more than 8 parameters not supported");
        }
    }

    public static Type MakeTupleType(Type[] types)
    {
        switch (types.Length)
        {
            case 1: return typeof(Tuple<>).MakeGenericType(types[0]);
            case 2: return typeof(Tuple<,>).MakeGenericType(types[0], types[1]);
            case 3: return typeof(Tuple<,,>).MakeGenericType(types[0], types[1], types[2]);
            case 4: return typeof(Tuple<,,,>).MakeGenericType(types[0], types[1], types[2], types[3]);
            case 5: return typeof(Tuple<,,,,>).MakeGenericType(types[0], types[1], types[2], types[3], types[4]);
            case 6: return typeof(Tuple<,,,,,>).MakeGenericType(types[0], types[1], types[2], types[3], types[4], types[5]);
            case 7: return typeof(Tuple<,,,,,,>).MakeGenericType(types[0], types[1], types[2], types[3], types[4], types[5], types[6]);
            case 8: return typeof(Tuple<,,,,,,,>).MakeGenericType(types[0], types[1], types[2], types[3], types[4], types[5], types[6], types[7]);
            default: throw new NotSupportedException("Tuples with more than 8 parameters not supported");
        }
    }

    public static Type[] AddArguments(
        ProcessorsRepository processors,
        FunctionContext callingFunction,
        List<IEmitNode> result,
        Parser.TreeNode[] arguments,
        FunctionContext currentFunction)
    {
        var parameters = callingFunction.ClrMethodInfo!.GetParameters();

        var types = new List<Type>();

        if (parameters.Length > 0)
        {
            if (parameters[^1].ParameterType.HasElementType
                && (parameters[^1].Member is not null && parameters[^1].GetCustomAttribute<ParamArrayAttribute>() != null
                    || (callingFunction.ClrMethodInfo.Attributes & (MethodAttributes)(1 << 30)) != 0))
            {
                var restParamElementType = parameters[^1].ParameterType.GetElementType()!;
                for (var i = 0; i < arguments.Length; i++)
                {
                    if (i < parameters.Length - 1)
                    {
                        result.AddRange(processors.Build(arguments[i], currentFunction));
                        if (result[^1].ResultType?.GetInterfaces().Contains(typeof(ITuple)) is true)
                        {
                            if (arguments.Length != 1)
                                throw new InvalidOperationException("Multiple value in single value context");

                            throw new NotImplementedException();
                        }

                        types.Add(result[^1].ResultType);
                    }
                    else
                    {
                        if (i == parameters.Length - 1)
                        {
                            result.Add(new NewArrayEmitNode(restParamElementType, arguments.Length - i));
                            types.Add(result[^1].ResultType);
                        }

                        result.Add(new SingleOpcodeEmitNode(OpCodes.Dup));
                        result.Add(new Constant(i - (parameters.Length - 1)));
                        result.AddRange(processors.Build(arguments[i], currentFunction));

                        if (restParamElementType != result[^1].ResultType)
                            result.AddRange(new ConvertEmitNode(result[^1].ResultType, restParamElementType));

                        result.Add(new StoreArrayValueEmitNode(restParamElementType));
                    }
                }

                if (arguments.Length < parameters.Length - 1)
                    throw new InvalidOperationException("Not enought arguments for function \"" + callingFunction.Name + "\"");
                else if (arguments.Length == parameters.Length - 1)
                    result.Add(new NewArrayEmitNode(restParamElementType, 0));
            }
            else
            {
                for (var i = 0; i < arguments.Length; i++)
                {
                    result.AddRange(processors.Build(arguments[i], currentFunction));
                    if (result[^1].ResultType?.GetInterfaces().Contains(typeof(ITuple)) is true)
                    {
                        if (arguments.Length != 1)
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

        return types.ToArray();
    }
}
