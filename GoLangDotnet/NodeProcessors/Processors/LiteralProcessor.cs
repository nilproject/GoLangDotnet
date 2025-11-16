using GoLang.StandardLibrary;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class LiteralProcessor(ProcessorsRepository processors) : StatementProcessor
{
    //public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    //{
    //    return false;
    //}

    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        switch (treeNode.Children[0].FragmentName)
        {
            case "BasicLit":
            {
                switch (treeNode.Children[0].Children[0].FragmentName)
                {
                    case "string_lit":
                    {
                        var (value, _, _) = StringConversions.Unquote(treeNode.Children[0].Children[0].Value, true);

                        //var moduleBuilder = method.Package.ClrModule as ModuleBuilder;
                        //var stringId = moduleBuilder!.GetStringMetadataToken(value!);

                        //var ilGenerator = ((MethodBuilder)method.ClrMethodInfo!).GetILGenerator();
                        //ilGenerator.Emit(OpCodes.Ldstr, stringId);

                        return [new Constant(value)];
                    }

                    case "int_lit":
                    {
                        switch (treeNode.Children[0].Children[0].Children[0].FragmentName)
                        {
                            case "decimal_lit":
                            {
                                var value = int.Parse(treeNode.Value);
                                //var moduleBuilder = method.Package.ClrModule as ModuleBuilder;
                                //var ilGenerator = ((MethodBuilder)method.ClrMethodInfo!).GetILGenerator();
                                //EmitHelpers.EmitPushConstant_I4(ilGenerator, value);
                                return [new Constant(value)];
                            }

                            default: throw new NotImplementedException();
                        }
                    }

                    default: throw new NotImplementedException();
                }
            }
            default: throw new NotImplementedException();
        }
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
