using System.Reflection;
using System.Reflection.Metadata;
using GoLang.StandardLibrary;
using NiL.PG;

namespace GoLangDotnet;

internal class ScopesManager()
{
    public readonly List<(Dictionary<string, Variable>? Entities, FileContext? FileContext, FunctionContext? functionContext)> ScopeStack = [];

    public (Dictionary<string, Variable>? Entities, FileContext? FileContext, FunctionContext? functionContext) Scope => ScopeStack.Count > 0 
        ? ScopeStack[^1].Entities is null 
            ? ScopeStack[^1] = ScopeStack[^1] with { Entities = [] } 
            : ScopeStack[^1]
        : throw new InvalidOperationException();

    public object? ResolveEntity(Parser.TreeNode identifier, bool allowTuples = false)
        => resolveEntity(identifier, ScopeStack, null, allowTuples);

    public static object? ResolveEntity(Parser.TreeNode identifier, FileContext fileContext, bool allowTuples = false)
        => resolveEntity(identifier, null, fileContext, allowTuples);

    private static object? resolveEntity(
        Parser.TreeNode identifier,
        List<(Dictionary<string, Variable>? Entities, FileContext? FileContext, FunctionContext? functionContext)>? scopeStack,
        FileContext? fileContext,
        bool allowTuples = false)
    {
        while (identifier.Value[0] == '(')
            identifier = identifier.Children.Count == 1 ? identifier.Children[0] : identifier.Children[1];

        if (identifier.FragmentName == "ParameterList")
        {
            var result = identifier
                .Enumerate("[ParameterDecl]")
                .SelectMany(x =>
                {
                    var type = resolveEntity(x["Type"]!, scopeStack, fileContext, true)!;
                    return x["[IdentifierList]"]!
                        .Enumerate("[identifier]", "[NextIdentifier]\\[identifier]")
                        .Select(identifier => new ParameterListItem(identifier.Value, (TypeInfo)type, x.Children[1].Value == "..."));
                })
                .ToArray();

            if (allowTuples)
                return convertParametersListToTuple(result);

            return result;
        }
        else
        {
            object? entity = null;
            var firstIdent = (identifier.Children.Count > 0 ? identifier.Children[0] : identifier).Value;
            for (var i = scopeStack is null ? 0 : scopeStack.Count - 1; i >= 0; i--)
            {
                if (scopeStack?[i].Entities?.TryGetValue(firstIdent, out var variable) is true)
                {
                    entity = variable;
                    break;
                }

                fileContext ??= scopeStack?[i].FileContext;

                if (i == 0 && fileContext != null)
                {
                    if (fileContext.Package.Functions.TryGetValue(firstIdent, out var function) is true)
                    {
                        entity = function;
                        break;
                    }

                    if (fileContext.Imports.TryGetValue(firstIdent, out var importedPackage) is true)
                    {
                        entity = importedPackage;
                        break;
                    }
                }
            }

            if (entity is null)
            {
                switch (identifier.Value)
                {
                    case "string": entity = typeof(string); break;
                    case "int": entity = typeof(int); break;
                    default: return null;
                }
            }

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
    }

    private static Type convertParametersListToTuple(ParameterListItem[] prms)
    {
        switch (prms.Length)
        {
            case 1: return prms[0].Type;
            case 2: return typeof(Tuple<,>).MakeGenericType(prms[0].Type, prms[1].Type);
            case 3: return typeof(Tuple<,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type);
            case 4: return typeof(Tuple<,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type);
            case 5: return typeof(Tuple<,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type);
            case 6: return typeof(Tuple<,,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type, prms[5].Type);
            case 7: return typeof(Tuple<,,,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type, prms[5].Type, prms[6].Type);
            case 8: return typeof(Tuple<,,,,,,,>).MakeGenericType(prms[0].Type, prms[1].Type, prms[2].Type, prms[3].Type, prms[4].Type, prms[5].Type, prms[6].Type, prms[7].Type);
            default: throw new NotSupportedException("Tuples with more than 8 parameters not supported");
        }
    }

    private record struct ScopeHandler(ScopesManager EntityResolver, int Count) : IDisposable
    {
        public void Dispose()
        {
            if (EntityResolver.ScopeStack.Count != Count)
                throw new InvalidOperationException("Scope disbalance");

            EntityResolver.ScopeStack.RemoveAt(Count - 1);
        }
    }

    internal IDisposable NewScope(FileContext? file = null, FunctionContext? functionContext = null)
    {
        var lastScope = ScopeStack.Count == 0 ? default : ScopeStack[^1];
        ScopeStack.Add((null, file ?? lastScope.FileContext, functionContext ?? lastScope.functionContext));
        return new ScopeHandler(this, ScopeStack.Count);
    }
}
