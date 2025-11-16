using System.Reflection;
using System.Reflection.Emit;
using System.Threading.Channels;
using GoLang.StandardLibrary;
using NiL.PG;

namespace GoLangDotnet;

internal class Scope
{
    public readonly Scope? Parent;
    public readonly FileContext? File;
    public readonly FunctionContext? Function;
    public readonly PackageContext? Package;
    public readonly ModuleBuilder? Module;
    public readonly Dictionary<string, Variable> Entities = [];
    public IReadOnlyDictionary<object, Scope> Children => _children;

    private readonly Dictionary<object, Scope> _children = new Dictionary<object, Scope>(EqualityComparer<object>.Create(ReferenceEquals, static x => x.GetHashCode()));

    public Scope(ModuleBuilder moduleBuilder)
    {
        Module = moduleBuilder;
    }

    public Scope GetChild(FunctionContext function)
    {
        if (!_children.TryGetValue(function, out var child))
            _children[function] = child = new(function, this);

        return child;
    }

    public Scope GetChild(FileContext fileContext)
    {
        if (!_children.TryGetValue(fileContext, out var child))
            _children[fileContext] = child = new(fileContext, this);

        return child;
    }

    public Scope GetChild(Parser.TreeNode treeNode)
    {
        if (!_children.TryGetValue(treeNode, out var child))
            _children[treeNode] = child = new(this);

        return child;
    }

    private Scope(PackageContext package)
    {
        Package = package;
    }

    private Scope(Scope parent)
    {
        File = parent.File;
        Function = parent.Function;
        Package = parent.Package;
        Module = parent.Module;
        Parent = parent;
    }

    private Scope(FunctionContext function, Scope parent)
    {
        Function = function;
        File = parent.File;
        Package = parent.Package;
        Module = parent.Module;
        Parent = parent;
    }

    private Scope(FileContext file, Scope scope)
    {
        Package = file.Package;
        File = file;
        Function = scope.Function;
        Module = scope.Module;
        Parent = scope;
    }

    public object? ResolveEntity(Parser.TreeNode identifier)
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
                    return ResolveTypeLiteral(typeDef);
                }

                case "TypeName":
                {
                    return ResolveEntity(typeDef);
                }

                default: throw new NotImplementedException();
            }
        }
        else if (identifier.FragmentName == "ParameterList")
        {
            var result = Utils.EnumerateParametersList(identifier, this).ToArray();
            return Utils.MakeTupleType(result);
        }
        else
        {
            object? entity = null;
            var firstIdent = (identifier.Children.Length > 0 ? identifier.Children[0] : identifier).Value;
            entity = ResolveEntity(firstIdent);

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
                        entity = (package.Fields.TryGetValue(key, out var field) ? field : null)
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

    public object? ResolveEntity(string entityName)
    {
        for (var scope = this; scope != null; scope = scope.Parent)
        {
            if (scope.Entities?.TryGetValue(entityName, out var variable) is true)
            {
                return variable;
            }

            if (scope.File is not null && scope.Parent?.File is null)
            {
                if (scope.File.Package.Functions.TryGetValue(entityName, out var function) is true)
                {
                    return function;
                }

                if (scope.File.Imports.TryGetValue(entityName, out var importedPackage) is true)
                {
                    return importedPackage;
                }
            }
        }

        return null;
    }

    private object? ResolveTypeLiteral(Parser.TreeNode typeDef)
    {
        switch (typeDef.Children[0].FragmentName)
        {
            case "ChannelType":
            {
                var itemType = ResolveEntity(typeDef.Children[0]["ElementType"]!);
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
}