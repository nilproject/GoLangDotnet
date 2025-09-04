using System.Reflection.Emit;
using GoLang.StandardLibrary;
using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal class LiteralBuilder : StatementBuilder
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        List<Dictionary<string, Variable>?> scopeStack,
        BuildersRepository builders,
        Type? expectedValueType)
    {
        switch (treeNode.Children[0].FragmentName)
        {
            case "BasicLit":
            {
                switch (treeNode.Children[0].Children[0].FragmentName)
                {
                    case "string_lit":
                    {
                        var value = StringConversions.Unquote(treeNode.Children[0].Children[0].Value).str;

                        var moduleBuilder = method.Package.ClrModule as ModuleBuilder;
                        var stringId = moduleBuilder!.GetStringMetadataToken(value!);

                        var ilGenerator = ((MethodBuilder)method.ClrMethodInfo!).GetILGenerator();
                        ilGenerator.Emit(OpCodes.Ldstr, stringId);

                        return typeof(string);
                    }

                    default: throw new NotImplementedException();
                }
            }
            default: throw new NotImplementedException();
        }
    }
}
