using System.Reflection;
using System.Reflection.Emit;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers;

internal class FunctionBuilder
{
    private static readonly Type _voidType = typeof(object).Assembly.GetType("System.Void")!;

    private readonly MethodBodyCompiler _bodyCompiler = new();

    private const MethodAttributes _methodAttributes = MethodAttributes.Static | MethodAttributes.Public | MethodAttributes.HideBySig;

    public void Build(FunctionContext method, ModuleBuilder moduleBuilder)
    {
        var generator = (method.ClrMethodInfo as MethodBuilder)!.GetILGenerator();
        _bodyCompiler.Build(method.Ast!["Body"]!, method);
        generator.Emit(OpCodes.Ret);
    }

    internal void DefineFileFunction(Parser.TreeNode function, FileContext file)
    {
        var functionName = function["FunctionName"]!.Value;
        var resultTypeName = function["Signature\\Result"]?.Value;
        var parametersTypes = function["Signature\\Parameters"]!
            .Enumerate("[ParameterList]\\[ParameterDecl]")
            .Select(p => file.Package.ResolveType(p.Value))
            .ToArray();

        var methodInfo = file.Package.ClrTypeBuilder!.DefineMethod(
            functionName,
            _methodAttributes,
            resultTypeName is null ? _voidType : file.Package.ResolveType(resultTypeName),
            parametersTypes);

        file.AddFunction(methodInfo, functionName, function);
    }
}
