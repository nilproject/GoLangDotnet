using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using GoLangDotnet.NodeProcessors.Processors;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors;

internal class FunctionProcessor(ScopesManager scopesManager, ProcessorsRepository processors)
{
    private static readonly Type _voidType = typeof(object).Assembly.GetType("System.Void")!;

    private const MethodAttributes _methodAttributes = MethodAttributes.Static | MethodAttributes.Public | MethodAttributes.HideBySig;

    public void Build(FunctionContext function, ModuleBuilder moduleBuilder)
    {
        using (scopesManager.NewScope(function.File, functionContext: function))
        {
            foreach (var prm in function.ClrMethodInfo!.GetParameters())
                scopesManager.Scope.Entities!.Add(prm.Name!, new(prm.Name!, prm.ParameterType, function.Package) { ClrParameterInfo = prm });

            if (function.ClrMethodInfo.ReturnParameter?.Name != null)
            {
                var prm = function.ClrMethodInfo.ReturnParameter;
                scopesManager.Scope.Entities!.Add(prm.Name, new(prm.Name, prm.ParameterType, function.Package));
            }
            else
            {
                var result = function.Ast!["Signature\\Result"];

                while (result?.Value[0] == '(')
                    result = result.Children.Count == 1 ? result.Children[0] : result.Children[1];

                if (result?.FragmentName == "ParameterList")
                {
                    var resultParameters = result is null
                    ? _voidType
                    : ScopesManager.ResolveEntity(result, scopesManager.Scope.FileContext!, false) ?? throw new InvalidOperationException("Unknown result type");

                    if (resultParameters is ParameterListItem[] parameterList)
                    {
                        foreach (var parameter in parameterList)
                        {
                            scopesManager.Scope.Entities!.Add(
                                parameter.Name,
                                new(parameter.Name, parameter.Type, function.Package));
                        }
                    }
                }
            }

            var emitNodes = processors.Build(function.Ast!["Body"]!, function).ToArray();
            var methodBuilder = (function.ClrMethodInfo as MethodBuilder)!;
            var generator = methodBuilder.GetILGenerator();            
            foreach (var node in emitNodes)
                node.Emit(methodBuilder, generator);
        }
    }

    public void DefineFileFunction(Parser.TreeNode function, FileContext file)
    {
        var functionName = function["FunctionName"]!.Value;
        var result = function["Signature\\Result"];
        var parametersNode = function["Signature\\Parameters"]!;
        var parameters = parametersNode.Value is "()" ? [] : ScopesManager.ResolveEntity(parametersNode, file) as ParameterListItem[];

        var parametersTypes = parameters!
            .Select(p =>
            {
                var type = p.Type ?? throw new InvalidOperationException("Unknown param type");
                if (p.Rest)
                    return type.MakeArrayType();

                return type;
            })
            .ToArray();

        while (result?.Value[0] == '(')
            result = result.Children.Count == 1 ? result.Children[0] : result.Children[1];

        var resultType = result is null
            ? _voidType
            : ScopesManager.ResolveEntity(result, file, true) ?? throw new InvalidOperationException("Unknown result type");

        var methodInfo = file.Package.ClrTypeBuilder!.DefineMethod(
            functionName,
            _methodAttributes,
            (Type)resultType,
            parametersTypes);

        for (int i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            var prm = methodInfo.DefineParameter(i + 1, ParameterAttributes.None, parameter.Name);
            if (parameter.Rest)
                prm.SetCustomAttribute(new CustomAttributeBuilder(typeof(ParamArrayAttribute).GetConstructor(Type.EmptyTypes)!, []));
        }

        if (result?.FragmentName == "ParameterList" && !((Type)resultType).GetInterfaces().Contains(typeof(ITuple)))
            methodInfo.DefineParameter(0, ParameterAttributes.None, result["[ParameterDecl]\\IdentifierList"]!.Value);

        file.AddFunction(methodInfo, functionName, function);
    }
}
