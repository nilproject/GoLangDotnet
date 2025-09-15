using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class FunctionProcessor(ScopesManager scopesManager, ProcessorsRepository processors)
{
    private const MethodAttributes _methodAttributes = MethodAttributes.Static | MethodAttributes.Public | MethodAttributes.HideBySig;

    public void Build(FunctionContext function, ModuleBuilder moduleBuilder)
    {
        using (scopesManager.NewScope(function.File, functionContext: function))
        {
            var methodBuilder = (function.ClrMethodInfo as MethodBuilder)!;
            var generator = methodBuilder.GetILGenerator();

            foreach (var prm in function.ClrMethodInfo!.GetParameters())
                scopesManager.Scope.Entities!.Add(prm.Name!, new(prm.Name!, prm.ParameterType, function.Package) { ClrParameterInfo = prm });

            if (function.ClrMethodInfo.ReturnParameter?.Name != null)
            {
                var prm = function.ClrMethodInfo.ReturnParameter;
                var local = generator.DeclareLocal(prm.ParameterType);
                scopesManager.Scope.Entities!.Add(prm.Name, new(prm.Name, prm.ParameterType, function.Package)
                {
                    ClrParameterInfo = prm,
                    //ClrLocalVariableInfo = local
                });
            }
            else
            {
                var result = function.Ast!["Signature\\Result"]?.Children[0];
                if (result?.FragmentName == "Parameters")
                {
                    var resultParameters = Utils.EnumerateParametersList(result, scopesManager).ToArray();
                    foreach (var parameter in resultParameters)
                    {
                        scopesManager.Scope.Entities!.Add(
                            parameter.Name,
                            new(parameter.Name, parameter.Type, function.Package)
                            {
                                //ClrLocalVariableInfo = generator.DeclareLocal(parameter.Type)
                            });
                    }

                    if (resultParameters.Length > 1)
                    {
                        scopesManager.Scope.Entities!.Add("<temp_ret>", new("<temp_ret>", methodBuilder.ReturnType, function.Package));
                    }
                }
            }

            var emitNodes = processors.Build(function.Ast!["Body"]!, function).ToArray();

            foreach (var node in emitNodes)
                node.Prepare(emitNodes, methodBuilder, generator);

            foreach (var node in emitNodes)
                node.Emit(methodBuilder, generator);

            if (emitNodes.Length == 0 || emitNodes[^1] is not SingleOpcodeEmitNode { OpCode.Value: 0x2a }) // ret
                generator.Emit(OpCodes.Ret);
        }
    }

    public void DefineFileFunction(Parser.TreeNode function)
    {
        var file = scopesManager.Scope.FileContext!;
        var functionName = function["FunctionName"]!.Value;
        var result = function["Signature\\Result"];
        var parametersNode = function["Signature\\Parameters"]!;
        var parameters = parametersNode.Value is "()" ? [] : Utils.EnumerateParametersList(parametersNode, scopesManager).ToArray();

        var parametersTypes = parameters!
            .Select(p =>
            {
                var type = p.Type ?? throw new InvalidOperationException("Unknown param type");
                if (p.Rest)
                    return type.MakeArrayType();

                return type;
            })
            .ToArray();

        var resultInfo = result is null
            ? []
            : result["[Parameters]"] is { } resultPrms
                ? Utils.EnumerateParametersList(resultPrms, scopesManager).ToArray()
                : [new ParameterListItem(
                        "",
                        (TypeInfo?)ScopesManager.ResolveEntity(result!["Type"]!, file) ?? throw new InvalidOperationException("Unknown result type"),
                        false)];

        var resultType = resultInfo switch
        {
            { Length: 0 } => typeof(void),
            { Length: 1 } => resultInfo[0].Type,
            _ => Utils.MakeTupleType(resultInfo)
        };

        if (result?.FragmentName == "ParameterList")
        {
            var returnParametersInfo = Utils.EnumerateParametersList(result, scopesManager).ToArray();
        }

        var methodInfo = file.Package.ClrTypeBuilder!.DefineMethod(
            functionName,
            _methodAttributes | (parameters.Length > 0 && parameters[^1].Rest ? (MethodAttributes)(1 << 30) : 0),
            resultType,
            parametersTypes);

        if (result?.FragmentName == "ParameterList")
        {
            if (resultInfo.Length == 1)
            {
                methodInfo.DefineParameter(0, ParameterAttributes.None, result["[ParameterDecl]\\IdentifierList"]!.Value);
            }
            else
            {
                var prm = methodInfo.DefineParameter(0, ParameterAttributes.None, null);
                prm.SetCustomAttribute(new(typeof(TupleElementNamesAttribute).GetConstructor([typeof(string[])])!, [resultInfo.Select(x => x.Name).ToArray()]));
            }
        }

        for (int i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            var prm = methodInfo.DefineParameter(i + 1, ParameterAttributes.None, parameter.Name);
            if (parameter.Rest)
                prm.SetCustomAttribute(new CustomAttributeBuilder(typeof(ParamArrayAttribute).GetConstructor(Type.EmptyTypes)!, []));
        }

        file.AddFunction(methodInfo, functionName, function);
    }
}
