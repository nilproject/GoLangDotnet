using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal class TryCatchFinallyBlockEmitNode : IEmitNode
{
    private enum TypeOfNode
    {
        Invalid,
        Try,
        Catch,
        Finally,
        EndOfBlock,
    }

    Type IEmitNode.ResultType => typeof(void);

    private TypeOfNode _type;
    private Type? _catchType;

    private TryCatchFinallyBlockEmitNode() { }

    void IEmitNode.Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        switch (_type)
        {
            case TypeOfNode.Try: generator.BeginExceptionBlock(); break;
            case TypeOfNode.Catch: generator.BeginCatchBlock(_catchType); break;
            case TypeOfNode.Finally: generator.BeginFinallyBlock(); break;
            case TypeOfNode.EndOfBlock: generator.EndExceptionBlock(); break;
            default: throw new InvalidOperationException();
        }
    }

    void IEmitNode.Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
    }

    public record struct ScopeController(ICollection<IEmitNode> emitNodes) : IDisposable
    {
        public void Dispose() => emitNodes?.Add(new TryCatchFinallyBlockEmitNode { _type = TypeOfNode.EndOfBlock });

        public void Catch(Type? type) => emitNodes?.Add(new TryCatchFinallyBlockEmitNode { _type = TypeOfNode.Finally, _catchType = type });

        public void Finally() => emitNodes?.Add(new TryCatchFinallyBlockEmitNode { _type = TypeOfNode.Finally });
    }

    public static ScopeController Scope(ICollection<IEmitNode> emitNodes)
    {
        emitNodes.Add(new TryCatchFinallyBlockEmitNode { _type = TypeOfNode.Try });
        return new ScopeController(emitNodes);
    }

    public override string ToString()
    {
        return _type.ToString();
    }
}
