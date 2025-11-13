using System.Reflection;
using System.Threading.Channels;
using GoLang.StandardLibrary;
using NiL.PG;

namespace GoLangDotnet;

internal class ScopesManager()
{
    public readonly List<Scope> ScopeStack = [];

    public Scope Scope => ScopeStack.Count > 0
        ? ScopeStack[^1].Entities is null
            ? ScopeStack[^1] = ScopeStack[^1] with { Entities = [] }
            : ScopeStack[^1]
        : throw new InvalidOperationException();

    public object? ResolveEntity(Parser.TreeNode identifier)
        => resolveEntity(identifier, this, null);

    public static object? ResolveEntity(Parser.TreeNode identifier, FileContext? fileContext)
        => resolveEntity(identifier, null, fileContext);

    private static object? resolveEntity(
        Parser.TreeNode identifier,
        ScopesManager? scopesManager,
        FileContext? fileContext)
    {
        while (identifier.Value[0] == '(')
            identifier = identifier.Children.Length == 1 ? identifier.Children[0] : identifier.Children[1];

        if (identifier.FragmentName == "Type")
        {
            while (identifier.Value[0] == '(')
                identifier = identifier.Children.Length == 1 ? identifier.Children[0] : identifier.Children[1];

            var typeDef = identifier.Children[0];
            switch (typeDef.FragmentName)
            {
                case "TypeLit":
                {
                    return ResolveTypeLiteral(typeDef, scopesManager, fileContext);
                }

                case "TypeName":
                {
                    return resolveEntity(typeDef, scopesManager, fileContext);
                }

                default: throw new NotImplementedException();
            }
        }
        else if (identifier.FragmentName == "ParameterList")
        {
            var result = Utils.EnumerateParametersList(identifier, scopesManager).ToArray();
            return Utils.MakeTupleType(result);
        }
        else
        {
            object? entity = null;
            var firstIdent = (identifier.Children.Length > 0 ? identifier.Children[0] : identifier).Value;
            entity = resolveEntity(scopesManager, firstIdent);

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

            for (var ci = 1; ci < identifier.Children.Length; ci++)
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

    private static object? ResolveTypeLiteral(Parser.TreeNode typeDef, ScopesManager? scopesManager, FileContext? fileContext)
    {
        switch (typeDef.Children[0].FragmentName)
        {
            case "ChannelType":
            {
                var itemType = resolveEntity(typeDef.Children[0]["ElementType"]!, scopesManager, fileContext);
                var channelType = typeDef.Children[0].Children[0].Value switch
                {
                    "<-" => typeof(ChannelReader<>),
                    "->" => typeof(ChannelWriter<>),
                    _ => typeof(Channel<>)
                };

                return channelType.MakeGenericType((itemType as Type)!);
            }
        }

        throw new NotImplementedException();
    }

    private static object? resolveEntity(ScopesManager? scopesManager, string entityName)
    {
        FileContext? fileContext = null;
        for (var i = scopesManager is null ? 0 : scopesManager.ScopeStack.Count - 1; i >= 0; i--)
        {
            if (scopesManager?.ScopeStack[i].Entities?.TryGetValue(entityName, out var variable) is true)
            {
                return variable;
            }

            fileContext ??= scopesManager?.ScopeStack[i].FileContext;

            if (i == 0 && fileContext != null)
            {
                if (fileContext.Package.Functions.TryGetValue(entityName, out var function) is true)
                {
                    return function;
                }

                if (fileContext.Imports.TryGetValue(entityName, out var importedPackage) is true)
                {
                    return importedPackage;
                }
            }
        }

        return null;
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
        ScopeStack.Add(new(null, file ?? lastScope?.FileContext, functionContext ?? lastScope?.FunctionContext));
        return new ScopeHandler(this, ScopeStack.Count);
    }

    internal object? ResolveEntity(string name) => resolveEntity(this, name);
}

internal record class Scope(Dictionary<string, Variable>? Entities, FileContext? FileContext, FunctionContext? FunctionContext)
{
    public Dictionary<string, Variable> Entities = Entities!;
    public FileContext? FileContext = FileContext;
    public FunctionContext? FunctionContext = FunctionContext;

}