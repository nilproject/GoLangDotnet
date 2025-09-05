using System.Reflection.Emit;
using GoLang.StandardLibrary;

namespace GoLangDotnet.NodeCompilers;

internal class PackageProcessor
{
    private readonly FunctionProcessor _functionCompiler = new();

    public void Build(PackageContext package, ScopesManager scopesManager, ModuleBuilder moduleBuilder)
    {
        foreach (var method in package.Functions)
        {
            if (method.Value.Ast != null)
            {
                _functionCompiler.Build(method.Value, scopesManager, moduleBuilder);
            }
        }

        package.ClrTypeBuilder!.CreateType();
    }

    internal void DefinePackageFunctions(PackageContext package, ModuleBuilder moduleBuilder)
    {
        foreach (var file in package.Files)
        {
            foreach (var function in file.Ast!.Enumerate("[TopLevelDecl]/[FunctionDecl]"))
            {
                _functionCompiler.DefineFileFunction(function, file);
            }
        }
    }

    internal void DefinePackage(PackageContext package, ModuleBuilder moduleBuilder)
    {
        package.ClrTypeBuilder = moduleBuilder.DefineType(
            package.Name,
            System.Reflection.TypeAttributes.Public
            | System.Reflection.TypeAttributes.Class
            | System.Reflection.TypeAttributes.Sealed
            | System.Reflection.TypeAttributes.Abstract
            | System.Reflection.TypeAttributes.AnsiClass);
    }

    internal void DefinePackageTypes(PackageContext package, ModuleBuilder moduleBuilder)
    {
        // TODO
    }
}
