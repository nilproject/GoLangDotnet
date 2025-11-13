using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet;

internal record Variable(string Name, Type Type, FunctionContext? Function)
{
    public bool IsReadonly;
    public FieldInfo? ClrFieldInfo;

    public PropertyInfo? ClrPropertyInfo;
    public ParameterInfo? ClrParameterInfo;
    public LocalBuilder? ClrLocalVariableInfo;
    
    public readonly HashSet<FunctionContext> ReferringFunctions = Function is not null ? [Function] : [];
}

internal record FunctionContext(string Name, PackageContext Package, FileContext? File, TypeContext? Type)
{
    public Parser.TreeNode? Ast;
    public MethodInfo? ClrMethodInfo;
    public StateMachineData? StateMachine;
    public bool IsPublic => !string.IsNullOrWhiteSpace(Name) && char.ToUpper(Name[0]) == Name[0];
}

internal record TypeContext(string Name, PackageContext Package)
{
    public Parser.TreeNode? Ast;
    public TypeInfo? ClrTypeInfo;
    public readonly Dictionary<string, FunctionContext> Methods = [];
}

internal record PackageContext(string Name)
{
    public TypeBuilder? ClrTypeBuilder;
    public Module? ClrModule;
    public readonly List<FileContext> Files = [];
    public readonly Dictionary<string, Variable> Variables = [];
    public readonly Dictionary<string, TypeContext> Types = [];
    public readonly Dictionary<string, FunctionContext> Functions = [];

    internal void AddFunction(MethodInfo methodInfo, string name, Parser.TreeNode? ast, FileContext? file)
    {
        for (var i = 0; ; i++)
        {
            var n = i == 0 ? name : name + "@" + i;
            if (!Functions.ContainsKey(n))
            {
                Functions.Add(n, new FunctionContext(n, this, file, null) { ClrMethodInfo = methodInfo, Ast = ast });
                return;
            }
        }
    }
}

internal record FileContext(string Name, PackageContext Package)
{
    public Parser.TreeNode? Ast;
    public readonly Dictionary<string, PackageContext> Imports = [];

    internal void AddFunction(MethodInfo methodInfo, string name, Parser.TreeNode? ast)
        => Package.AddFunction(methodInfo, name, ast, this);
}

internal class CompileContext
{
    public readonly Dictionary<string, PackageContext> OwnPackages = [];
    public readonly Dictionary<string, PackageContext> AvailablePackages = [];
}
