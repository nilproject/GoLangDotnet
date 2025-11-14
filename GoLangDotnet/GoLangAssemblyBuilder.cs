using System.Reflection;
using System.Reflection.Emit;
using GoLang.StandardLibrary;
using GoLangDotnet.NodeProcessors.Processors;
using NiL.PG;

namespace GoLangDotnet;

public class GoLangAssemblyBuilder
{
    private static readonly Assembly _goLangStandardLibrary = typeof(FormattedIo).Assembly;

    public readonly List<Assembly> ReferencedAssemblies = [];

    public readonly List<(string Name, Parser.TreeNode Ast)> Files = [];

    public readonly AssemblyName AssemblyName;

    public GoLangAssemblyBuilder(AssemblyName assemblyName)
    {
        AssemblyName = assemblyName;
    }

    public (PersistedAssemblyBuilder Assembly, MethodInfo? EntryPoint) Build()
    {
        var context = new CompileContext();

        foreach (var assembly in ReferencedAssemblies.Concat([_goLangStandardLibrary]))
        {
            foreach (var type in assembly.GetTypes())
            {
                var packageAttr = type.GetCustomAttribute<GoLangPackageAttribute>();
                if (packageAttr != null)
                    context.AvailablePackages[packageAttr.Name] = buildGoPackageForClrType(type, packageAttr);
            }
        }

        foreach (var fileInfo in Files)
        {
            var packageName = fileInfo.Ast["PackageClause"]!["PackageName"]!.Value;

            if (!context.OwnPackages.TryGetValue(packageName, out var package))
            {
                context.OwnPackages.Add(packageName, package = new PackageContext(packageName));
                context.AvailablePackages.Add(packageName, package);
            }

            package.Files.Add(new FileContext(fileInfo.Name, package) { Ast = fileInfo.Ast });
        }

        foreach (var fileContext in context.OwnPackages.Values.SelectMany(x => x.Files))
        {
            if (fileContext.Ast is null)
                continue;

            foreach (var import in fileContext.Ast.Children.Where(x => x.FragmentName == "ImportDecl"))
            {
                var importPath = StringConversions.Unquote(import["path"]!.Value).str!;
                var importName = import["name"]?.Value ?? importPath;
                fileContext.Imports.Add(importName, context.AvailablePackages[importPath]);
            }
        }

        return buildAssembly(context);
    }

    private (PersistedAssemblyBuilder Assembly, MethodInfo? EntryPoint) buildAssembly(CompileContext context)
    {
        var assembly = new PersistedAssemblyBuilder(AssemblyName, _goLangStandardLibrary);
        var moduleBuilder = assembly.DefineDynamicModule(AssemblyName.FullName);
        var rootScope = new Scope(moduleBuilder);
        var packageCompiler = new PackageProcessor();

        foreach (var package in context.OwnPackages.Values)
            packageCompiler.DefinePackage(package, moduleBuilder);

        foreach (var package in context.OwnPackages.Values)
            packageCompiler.DefinePackageTypes(package, moduleBuilder);

        foreach (var package in context.OwnPackages.Values)
            packageCompiler.DefinePackageFunctions(package, rootScope);

        foreach (var package in context.OwnPackages.Values)
            packageCompiler.Build(package, rootScope);

        var entryPoint = context.OwnPackages.TryGetValue("main", out var pack)
                      && pack.Functions.TryGetValue("main", out var func)
            ? func.ClrMethodInfo
            : null;
        return (assembly, entryPoint);
    }

    private static PackageContext buildGoPackageForClrType(Type type, GoLangPackageAttribute? packageAttr)
    {
        var packageName = (packageAttr ?? type.GetCustomAttribute<GoLangPackageAttribute>())?.Name ?? type.FullName ?? type.Name;
        var package = new PackageContext(packageName);
        var scope = new Scope(package);
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            var name = field.GetCustomAttribute<GoLangAliasAttribute>()?.Alias ?? field.Name;
            package.Variables.Add(name, new Variable(name, field.FieldType, scope) { ClrFieldInfo = field });
        }

        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Static))
        {
            var name = property.GetCustomAttribute<GoLangAliasAttribute>()?.Alias ?? property.Name;
            package.Variables.Add(name, new Variable(name, property.PropertyType, scope) { ClrPropertyInfo = property });
        }

        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            var name = method.GetCustomAttribute<GoLangAliasAttribute>()?.Alias ?? method.Name;
            package.AddFunction(method, name, null, null);
        }

        return package;
    }
}
