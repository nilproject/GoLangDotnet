using System.Reflection.Emit;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class PackageProcessor()
{
    private readonly FunctionProcessor _functionCompiler = new(new());

    public void Build(PackageContext package, Scope scope)
    {
        foreach (var method in package.Functions)
        {
            if (method.Value.Ast != null)
            {
                var fileScope = new Scope(method.Value.File!, scope);
                _functionCompiler.Build(method.Value, fileScope);
            }
        }

        package.ClrTypeBuilder!.CreateType();
    }

    internal void DefinePackageFunctions(PackageContext package, Scope scope)
    {
        foreach (var file in package.Files)
        {
            var fileScope = new Scope(file, scope);
            foreach (var function in file.Ast!.Enumerate("[TopLevelDecl]/[FunctionDecl]"))
            {
                _functionCompiler.DefineFileFunction(function, fileScope);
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
