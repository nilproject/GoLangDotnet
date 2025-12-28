using System.Reflection;
using System.Reflection.Emit;
using System.Threading.Channels;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class SendStmtProcessor(ProcessorsRepository processors) : StatementProcessor
{
    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        var leftNodes = processors.BuildEmitNodes(treeNode["Channel"]!, scope).ToList();
        var rightNodes = processors.BuildEmitNodes(treeNode["Expression"]!, scope).ToList();

        // send
        if (leftNodes[^1].ResultType.IsConstructedGenericType 
            && (leftNodes[^1].ResultType.GetGenericTypeDefinition() == typeof(Channel<>)
                || leftNodes[^1].ResultType.GetGenericTypeDefinition() == typeof(ChannelWriter<>)))
        {
            var channelType = leftNodes[^1].ResultType;

            var valueType = channelType.GetGenericArguments()[0];
            if (valueType != rightNodes[^1].ResultType)
                throw new InvalidOperationException("Incompatible value type");

            if (channelType.GetGenericTypeDefinition() == typeof(Channel<>))
            {
                leftNodes.Add(new GetPropertyEmitNode(channelType.GetProperty(nameof(Channel<>.Writer))!));
                var readerType = leftNodes[^1].ResultType;

                leftNodes.AddRange(rightNodes);

                leftNodes.Add(new GetPropertyEmitNode(typeof(CancellationToken).GetProperty(nameof(CancellationToken.None), BindingFlags.Static | BindingFlags.Public)!));
                leftNodes.Add(new CallEmitNode(readerType.GetMethod(nameof(ChannelWriter<>.WriteAsync))!));
                leftNodes.Add(new SingleOpcodeEmitNode(OpCodes.Pop));

                return leftNodes;
            }
            else
            {
                throw new NotImplementedException();
            }
        }
        else // read
        {
            throw new NotImplementedException();
        }
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
