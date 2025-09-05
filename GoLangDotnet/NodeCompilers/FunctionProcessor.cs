using System.Reflection;
using System.Reflection.Emit;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers;

internal class FunctionProcessor
{
    private static readonly Type _voidType = typeof(object).Assembly.GetType("System.Void")!;

    private readonly MethodBodyProcessor _bodyCompiler = new();

    private const MethodAttributes _methodAttributes = MethodAttributes.Static | MethodAttributes.Public | MethodAttributes.HideBySig;

    public void Build(FunctionContext method, ScopesManager scopesManager, ModuleBuilder moduleBuilder)
    {
        var generator = (method.ClrMethodInfo as MethodBuilder)!.GetILGenerator();

        using(scopesManager.NewScope(method.File))
        _bodyCompiler.Build(method.Ast!["Body"]!, scopesManager, method);
        
        generator.Emit(OpCodes.Ret);
    }

    public void DefineFileFunction(Parser.TreeNode function, FileContext file)
    {
        var functionName = function["FunctionName"]!.Value;
        var resultTypeName = function["Signature\\Result"];
        var parametersTypes = function["Signature\\Parameters"]!
            .Enumerate("[ParameterList]\\[ParameterDecl]")
            .Select(p => ScopesManager.ResolveEntity(p, file) as TypeInfo ?? throw new InvalidOperationException("Unknown param type"))
            .ToArray();

        var methodInfo = file.Package.ClrTypeBuilder!.DefineMethod(
            functionName,
            _methodAttributes,
            resultTypeName is null ? _voidType : ScopesManager.ResolveEntity(resultTypeName, file) as TypeInfo ?? throw new InvalidOperationException("Unknown result type"),
            parametersTypes);

        file.AddFunction(methodInfo, functionName, function);
    }
}
