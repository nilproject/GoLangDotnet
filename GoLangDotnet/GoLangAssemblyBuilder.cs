using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using GoLang.StandardLibrary;
using GoLangDotnet.CodeDom;
using GoLangDotnet.NodeCompilers;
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

        foreach (var package in context.OwnPackages.Values.SelectMany(x => x.Files))
        {
            if (package.Ast is null)
                continue;

            foreach (var import in package.Ast.Children.Where(x => x.FragmentName == "ImportDecl"))
            {
                var importPath = StringConversions.Unquote(import["path"]!.Value).str!;
                var importName = import["name"]?.Value ?? importPath;
                package.Imports.Add(importName, context.AvailablePackages[importPath]);
            }
        }

        return BuildAssembly(context);
    }

    private (PersistedAssemblyBuilder Assembly, MethodInfo? EntryPoint) BuildAssembly(CompileContext context)
    {
        var assembly = new PersistedAssemblyBuilder(AssemblyName, _goLangStandardLibrary);
        var moduleBuilder = assembly.DefineDynamicModule(AssemblyName.FullName);
        var packageCompiler = new PackageProcessor();
        var scopesManager = new ScopesManager();

        foreach (var package in context.OwnPackages.Values)
        {
            package.ClrModule = moduleBuilder;
            packageCompiler.DefinePackage(package, moduleBuilder);
        }

        foreach (var package in context.OwnPackages.Values)
            packageCompiler.DefinePackageTypes(package, moduleBuilder);

        foreach (var package in context.OwnPackages.Values)
            packageCompiler.DefinePackageFunctions(package, moduleBuilder);

        foreach (var package in context.OwnPackages.Values)
            packageCompiler.Build(package, scopesManager, moduleBuilder);

        var entryPoint = context.OwnPackages.TryGetValue("main", out var pack)
                      && pack.Functions.TryGetValue("main", out var func)
            ? func.ClrMethodInfo
            : null;
        return (assembly, entryPoint);
    }

    private PackageContext buildGoPackageForClrType(Type type, GoLangPackageAttribute? packageAttr)
    {
        var packageName = (packageAttr ?? type.GetCustomAttribute<GoLangPackageAttribute>())?.Name ?? type.FullName ?? type.Name;
        var package = new PackageContext(packageName);
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            var name = field.GetCustomAttribute<GoLangAliasAttribute>()?.Alias ?? field.Name;
            package.Variables.Add(name, new Variable(name, package) { ClrFieldInfo = field });
        }

        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Static))
        {
            var name = property.GetCustomAttribute<GoLangAliasAttribute>()?.Alias ?? property.Name;
            package.Variables.Add(name, new Variable(name, package) { ClrPropertyInfo = property });
        }

        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            var name = method.GetCustomAttribute<GoLangAliasAttribute>()?.Alias ?? method.Name;
            package.AddFunction(method, name, null, null);
        }

        return package;
    }
}
