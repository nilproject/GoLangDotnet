using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal abstract class StatementProcessor
{
    public abstract Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        ScopesManager entityResolver,
        ProcessorsRepository builders,
        Type? expectedValueType);

    public abstract bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors);
}
