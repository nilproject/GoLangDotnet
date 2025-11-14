using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet;

internal record Variable(string Name, Type Type, Scope Scope)
{
    public bool IsReadonly;
    public FieldInfo? ClrFieldInfo;
    public PropertyInfo? ClrPropertyInfo;
    public ParameterInfo? ClrParameterInfo;
    public LocalBuilder? ClrLocalVariableInfo;

    public bool IsBacked => (ClrLocalVariableInfo is not null || ClrParameterInfo is not null) && ClrFieldInfo != null;

    public readonly HashSet<FunctionContext> ReferringFunctions = Scope.Function is not null ? [Scope.Function] : [];
}

internal record FunctionContext(string Name, FileContext? File, FunctionContext? ParentFunction)
{
    public Parser.TreeNode? Ast;
    public MethodInfo? ClrMethodInfo;
    public StateMachineData? StateMachine;
    public List<FunctionContext>? NestedFunctions;
    public TypeBuilder? ExternScope;
    public List<FunctionContext>? DirectlyCalledBy;
    public List<FunctionContext>? DirectlyCallsTo;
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
                Functions.Add(n, new FunctionContext(n, file, null) { ClrMethodInfo = methodInfo, Ast = ast });
                return;
            }
        }
    }
}

internal record FileContext(string Name, PackageContext Package)
{
    public Parser.TreeNode? Ast;
    public readonly List<FunctionContext> Functions = [];
    public readonly Dictionary<string, PackageContext> Imports = [];

    internal void AddFunction(MethodInfo methodInfo, string name, Parser.TreeNode? ast)
    {
        Package.AddFunction(methodInfo, name, ast, this);
    }
}

internal class CompileContext
{
    public readonly Dictionary<string, PackageContext> OwnPackages = [];
    public readonly Dictionary<string, PackageContext> AvailablePackages = [];
}
