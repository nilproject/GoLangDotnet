using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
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

        using (scopesManager.NewScope(method.File))
            _bodyCompiler.Build(method.Ast!["Body"]!, scopesManager, method);

        generator.Emit(OpCodes.Ret);
    }

    public void DefineFileFunction(Parser.TreeNode function, FileContext file)
    {
        var functionName = function["FunctionName"]!.Value;
        var result = function["Signature\\Result"];
        var parameters = function!
            .Enumerate("Signature\\Parameters\\[ParameterList]\\[ParameterDecl]")
            .SelectMany(x =>
            {
                var type = ScopesManager.ResolveEntity(x["Type"]!, file)!;
                return x["[IdentifierList]"]!
                    .Enumerate("[identifier]", "[NextIdentifier]\\[identifier]")
                    .Select(identifier => new ParameterListItem(identifier.Value, (TypeInfo)type, x.Children[1].Value == "..."));
            })
            .ToArray();

        var parametersTypes = parameters
            .Select(p =>
            {
                var type = p.Type as TypeInfo ?? throw new InvalidOperationException("Unknown param type");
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
