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
        Debug.Assert(treeNode.Children[0].FragmentName is "Expression");

        yield return treeNode.Children[0];

        for (int i = 1; i < treeNode.Children.Length; i++)
        {
            if (treeNode.Children[i].FragmentName == "NextExpression")
                yield return treeNode.Children[i].Children[1];
        }
    }

    public static IEnumerable<ParameterItem> EnumerateParametersList(Parser.TreeNode treeNode, Scope scope)
    {
        return treeNode
                .Enumerate("[ParameterList]\\[ParameterDecl]")
                .SelectMany(x =>
                {
                    var isRest = x["..."]?.Value is not null;

                    var type = (Type)scope.ResolveEntity(x["Type"]!)!;
                    if (isRest)
                        type = type.MakeArrayType();

                    var identifiers = x["[IdentifierList]"];
                    var prms = identifiers is null
                        ? [new ParameterItem(null, type, isRest)]
                        : EnumerateIdentifiers(identifiers).Select(identifier => new ParameterItem(identifier.Value, type, isRest));

                    return prms;
                });
    }

    public static IEnumerable<Parser.TreeNode> EnumerateIdentifiers(Parser.TreeNode astNode)
    {
        return astNode.Enumerate("[identifier]", "[NextIdentifier]\\[identifier]");
    }

    public static Type MakeTupleType(ParameterItem[] prms)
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
        ParameterItem[] parameters,
        List<IEmitNode> emitNodes,
        Parser.TreeNode[] arguments,
        Scope scope,
        string functionName)
    {
        var types = new List<Type>();

        if (arguments.Length == 1)
        {
            emitNodes.AddRange(processors.BuildEmitNodes(arguments[0], scope));
            if (emitNodes[^1].ResultType?.GetInterfaces().Contains(typeof(ITuple)) is true)
            {
                if (arguments.Length != 1)
                    throw new InvalidOperationException("Multiple value in single value context");

                if (emitNodes[^1].ResultType.IsValueType)
                {
                    var fields = emitNodes[^1].ResultType.GetFields();
                    if (fields.Length != parameters.Length && (parameters.Length == 0 || !parameters[^1].IsRestParameter))
                        throw new InvalidOperationException("Mismatch numbers of values");

                    emitNodes.Add(new UnpackTupleEmitNode(emitNodes[^1].ResultType!, parameters));
                }
                else
                {
                    var props = emitNodes[^1].ResultType.GetProperties();
                    if (props.Length != parameters.Length && (parameters.Length == 0 || !parameters[^1].IsRestParameter))
                        throw new InvalidOperationException("Mismatch numbers of values");

                    emitNodes.Add(new UnpackTupleEmitNode(emitNodes[^1].ResultType!, parameters));
                }
            }
            else
            {
                if (parameters.Length != 1)
                    throw new InvalidOperationException("Mismatch numbers of values");

                if (parameters[0].Type.HasElementType && parameters[0].IsRestParameter)
                {
                    var restParamElementType = parameters[0].Type.GetElementType()!;
                    emitNodes.Insert(0, new NewArrayEmitNode(restParamElementType, 1));
                    emitNodes.Insert(1, new SingleOpcodeEmitNode(OpCodes.Dup));
                    emitNodes.Insert(2, new Constant(0));

                    if (restParamElementType != emitNodes[^1].ResultType)
                        emitNodes.AddRange(new ConvertEmitNode(emitNodes[^1].ResultType, restParamElementType));

                    emitNodes.Add(new StoreArrayValueEmitNode(restParamElementType));

                    types.Add(emitNodes[^1].ResultType);
                }
                else
                {
                    if (parameters[0].Type != emitNodes[^1].ResultType)
                        emitNodes.AddRange(new ConvertEmitNode(emitNodes[^1].ResultType, parameters[0].Type));

                    types.Add(emitNodes[^1].ResultType);
                }
            }
        }
        else if (parameters.Length > 0 && parameters[^1].Type.HasElementType && parameters[^1].IsRestParameter)
        {
            var restParamElementType = parameters[^1].Type.GetElementType()!;
            for (var i = 0; i < arguments.Length; i++)
            {
                if (i < parameters.Length - 1)
                {
                    emitNodes.AddRange(processors.BuildEmitNodes(arguments[i], scope));
                    if (emitNodes[^1].ResultType?.GetInterfaces().Contains(typeof(ITuple)) is true)
                    {
                        if (arguments.Length != 1)
                            throw new InvalidOperationException("Multiple value in single value context");

                        throw new NotImplementedException();
                    }

                    types.Add(emitNodes[^1].ResultType);
                }
                else
                {
                    if (i == parameters.Length - 1)
                    {
                        emitNodes.Add(new NewArrayEmitNode(restParamElementType, arguments.Length - i));
                        types.Add(emitNodes[^1].ResultType);
                    }

                    emitNodes.Add(new SingleOpcodeEmitNode(OpCodes.Dup));
                    emitNodes.Add(new Constant(i - (parameters.Length - 1)));
                    emitNodes.AddRange(processors.BuildEmitNodes(arguments[i], scope));

                    if (restParamElementType != emitNodes[^1].ResultType)
                        emitNodes.AddRange(new ConvertEmitNode(emitNodes[^1].ResultType, restParamElementType));

                    emitNodes.Add(new StoreArrayValueEmitNode(restParamElementType));
                }
            }

            if (arguments.Length < parameters.Length - 1)
                throw new InvalidOperationException("Not enought arguments for function \"" + functionName + "\"");
            else if (arguments.Length == parameters.Length - 1)
                emitNodes.Add(new NewArrayEmitNode(restParamElementType, 0));

            types.Add(emitNodes[^1].ResultType);
        }
        else
        {
            for (var i = 0; i < arguments.Length; i++)
            {
                emitNodes.AddRange(processors.BuildEmitNodes(arguments[i], scope));
            }
        }

        return [.. types];
    }
}
