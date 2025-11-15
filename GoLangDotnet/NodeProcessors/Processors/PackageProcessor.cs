using System.Reflection.Emit;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class PackageProcessor()
{
    private readonly FunctionProcessor _functionProcessor = new(new());

    public void Build(PackageContext package, Scope scope)
    {
        foreach (var method in package.Functions)
        {
            if (method.Value.Ast != null)
            {
                var fileScope = new Scope(method.Value.File!, scope);
                _functionProcessor.DefineClrFunction(method.Value, fileScope);
            }
        }

        foreach (var method in package.Functions)
        {
            if (method.Value.Ast != null)
            {
                var fileScope = new Scope(method.Value.File!, scope);
                _functionProcessor.Build(method.Value, fileScope);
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
                _functionProcessor.InitFunctionContext(function, fileScope);
            }
        }
    }

    internal bool PreparePackage(PackageContext package, Scope scope)
    {
        var result = false;
        while (true)
        {
            var repeat = false;
            foreach (var file in package.Files)
            {
                var fileScope = new Scope(file, scope);
                foreach (var function in package.Functions)
                {
                    if (function.Value.File == file)
                    {
                        repeat |= _functionProcessor.Prepare(function.Value, fileScope);
                    }
                }
            }

            if (!repeat)
                break;

            result = true;
        }

        return result;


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
