using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using GoLangDotnet.CodeDom;
using NiL.PG;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace GoLangDotnet;

internal record Variable(string Name, PackageContext Package)
{
    public bool IsReadonly;
    public FieldInfo? ClrFieldInfo;
    public PropertyInfo? ClrPropertyInfo;
}

internal record FunctionContext(string Name, PackageContext Package, FileContext? File)
{
    public Parser.TreeNode? Ast;
    public MethodInfo? ClrMethodInfo;
    public bool IsPublic => !string.IsNullOrWhiteSpace(Name) && char.ToUpper(Name[0]) == Name[0];
}

internal record MethodContext(string Name, TypeContext Type)
{
    public Parser.TreeNode? Ast;
    public MethodInfo? ClrMethodInfo;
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
                Functions.Add(n, new FunctionContext(n, this, file) { ClrMethodInfo = methodInfo, Ast = ast });
                return;
            }
        }
    }

    internal Type ResolveType(string resultTypeName)
    {
        throw new NotImplementedException();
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
