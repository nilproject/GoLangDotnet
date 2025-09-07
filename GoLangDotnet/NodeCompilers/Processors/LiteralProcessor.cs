using System.Reflection.Emit;
using GoLang.StandardLibrary;
using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal class LiteralProcessor : StatementProcessor
{
    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        ScopesManager entityResolver,
        ProcessorsRepository builders,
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

                    case "int_lit":
                    {
                        switch (treeNode.Children[0].Children[0].Children[0].FragmentName)
                        {
                            case "decimal_lit":
                            {
                                var value = int.Parse(treeNode.Value);
                                var moduleBuilder = method.Package.ClrModule as ModuleBuilder;
                                var ilGenerator = ((MethodBuilder)method.ClrMethodInfo!).GetILGenerator();
                                EmitHelpers.EmitPushConstant_I4(ilGenerator, value);
                                break;
                            }

                            default: throw new NotImplementedException();
                        }

                        return typeof(int);
                    }

                    default: throw new NotImplementedException();
                }
            }
            default: throw new NotImplementedException();
        }
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
