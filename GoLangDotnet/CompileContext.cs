using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet;

internal record Field(string Name, Type Type)
{
    public bool IsReadonly;
    public FieldInfo? ClrFieldInfo;
    public PropertyInfo? ClrPropertyInfo;
}

internal record Variable(string Name, Type Type, Scope? Scope)
{
    private readonly Type _type = Type;

    public bool IsReadonly;
    public FieldInfo? ClrFieldInfo;
    public ParameterInfo? ClrParameterInfo;
    public LocalBuilder? ClrLocalVariableInfo;

    public Type Type => ClrFieldInfo?.FieldType ?? ClrParameterInfo?.ParameterType ?? ClrLocalVariableInfo?.LocalType ?? _type;

    public bool IsBacked => (ClrLocalVariableInfo is not null || ClrParameterInfo is not null) && ClrFieldInfo != null;

    public readonly HashSet<FunctionContext> ReferringFunctions = Scope?.Function is not null ? [Scope.Function] : [];
}

internal record FunctionContext(string Name, FileContext? File, FunctionContext? ParentFunction)
{
    public Parser.TreeNode? Ast;
    public MethodInfo? ClrMethodInfo;
    public StateMachineData? StateMachine;
    public List<FunctionContext>? NestedFunctions;
    public TypeBuilder? ClosureTypeBuilder;
    public Variable? ClosureVariable;
    public List<FunctionContext>? DirectlyCalledBy;
    public List<FunctionContext>? DirectlyCallsTo;
    public required ParameterItem[] Returns;
    public required ParameterItem[] Parameters;
    public required Type ReturnType;
    public required bool ContainsRestParamter;
    public IEmitNode[]? EmitNodes;
    public bool IsPublic => !string.IsNullOrWhiteSpace(Name) && char.ToUpper(Name[0]) == Name[0];

    public override int GetHashCode() => Name.GetHashCode();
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
    public readonly Dictionary<string, Field> Fields = [];
    public readonly Dictionary<string, TypeContext> Types = [];
    public readonly Dictionary<string, FunctionContext> Functions = [];
}

internal record FileContext(string Name, PackageContext Package)
{
    public Parser.TreeNode? Ast;
    public readonly Dictionary<string, PackageContext> Imports = [];

    public override int GetHashCode() => Name.GetHashCode();
}

internal class CompileContext
{
    public readonly Dictionary<string, PackageContext> OwnPackages = [];
    public readonly Dictionary<string, PackageContext> AvailablePackages = [];
}
