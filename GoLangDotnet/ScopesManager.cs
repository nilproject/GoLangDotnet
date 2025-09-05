using System.Reflection;
using GoLang.StandardLibrary;
using NiL.PG;

namespace GoLangDotnet;

internal class ScopesManager()
{
    public readonly List<(Dictionary<string, Variable>? Entities, FileContext? FileContext)> ScopeStack = [];

    public object? ResolveEntity(Parser.TreeNode identifier) 
        => resolveEntity(identifier, ScopeStack, null);

    public static object? ResolveEntity(Parser.TreeNode identifier, FileContext fileContext)
        => resolveEntity(identifier, null, fileContext);

    private static object? resolveEntity(
        Parser.TreeNode identifier,
        List<(Dictionary<string, Variable>? Entities, FileContext? FileContext)>? scopeStack, 
        FileContext? fileContext)
    {
        object? entity = null;

        for (var i = scopeStack is null ? 0 : scopeStack.Count - 1; i >= 0; i--)
        {
            if (scopeStack?[i].Entities?.TryGetValue(identifier.Children[0].Value, out var variable) is true)
            {
                entity = variable;
                break;
            }

            fileContext ??= scopeStack?[i].FileContext;

            if (i == 0 && fileContext != null)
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
        {
            switch (identifier.Children[0].Value)
            {
                case "string": entity = typeof(string); break;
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

    private record struct ScopeHandler(ScopesManager EntityResolver, int Count) : IDisposable
    {
        public void Dispose()
        {
            if (EntityResolver.ScopeStack.Count != Count)
                throw new InvalidOperationException("Scope disbalance");

            EntityResolver.ScopeStack.RemoveAt(Count - 1);
        }
    }

    internal IDisposable NewScope(FileContext? file = null)
    {
        ScopeStack.Add((null, file ?? (ScopeStack.Count == 0 ? null : ScopeStack[^1].FileContext)));
        return new ScopeHandler(this, ScopeStack.Count);
    }
}
