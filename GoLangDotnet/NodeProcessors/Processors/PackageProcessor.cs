using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class PackageProcessor()
{
    private readonly FunctionProcessor _functionProcessor = new(new());

    public void BuildEmitNodes(PackageContext package, Scope scope)
    {
        foreach (var method in package.Functions)
        {
            if (method.Value.Ast != null)
            {
                var fileScope = scope.GetChild(method.Value.File!);
                _functionProcessor.BuildEmitNodes(method.Value, fileScope);
            }
        }
    }

    public void Emit(PackageContext package, Scope scope)
    {
        foreach (var method in package.Functions)
        {
            if (method.Value.Ast != null)
            {
                var fileScope = scope.GetChild(method.Value.File!);
                var functionScope = fileScope.GetChild(method.Value);
                for (int i = 0; i < method.Value.EmitNodes!.Length; i++)
                    method.Value.EmitNodes[i].Prepare(scope.Module!, functionScope);
            }
        }

        foreach (var method in package.Functions)
        {
            if (method.Value.Ast != null)
            {
                _functionProcessor.DefineClrFunction(method.Value, method.Value.File!.Package);
            }
        }

        foreach (var method in package.Functions)
        {
            if (method.Value.Ast != null)
            {
                var fileScope = scope.GetChild(method.Value.File!);
                var functionScope = fileScope.GetChild(method.Value);
                _functionProcessor.Emit(method.Value, functionScope);
            }
        }

        package.ClrTypeBuilder!.CreateType();
    }

    internal void DefinePackageFunctions(PackageContext package, Scope scope)
    {
        foreach (var file in package.Files)
        {
            var fileScope = scope.GetChild(file);
            foreach (var functionAst in file.Ast!.Enumerate("[TopLevelDecl]/[FunctionDecl]"))
            {
                var function = _functionProcessor.InitFunctionContext(functionAst, fileScope);
                package.Functions.Add(function.Name, function);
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
