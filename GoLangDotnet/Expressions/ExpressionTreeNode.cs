using System.Diagnostics.Contracts;
using GoLangDotnet.Emitting;

namespace GoLangDotnet.Expressions;

internal class ExpressionTreeNode
{
    private readonly Type? _type;
    private readonly Operation _operation;
    private readonly IList<IEmitNode>? _emitNodes;
    private ExpressionTreeNode? _operand0;
    private ExpressionTreeNode? _operand1;

    public Type? Type => _type;

    public IList<IEmitNode>? EmitNodes => _emitNodes;

    internal ExpressionTreeNode? Operand0 => _operand0;

    internal ExpressionTreeNode? Operand1 => _operand1;

    public Operation Operation => _operation;

    public ExpressionTreeNode(
        Operation operation,
        IList<IEmitNode>? emitNodes,
        ExpressionTreeNode? operand0,
        ExpressionTreeNode? operand1)
    {
        _operation = operation;
        _emitNodes = emitNodes;
        _operand0 = operand0;
        _operand1 = operand1;

        if (emitNodes?.Count > 0)
        {
            _type = emitNodes[^1].ResultType;
        }
        else
        {
            _type = resolveType();
        }
    }

    private Type? resolveType()
    {
        switch (_operation)
        {
            case Operation.Equal:
            case Operation.NotEqual:
            case Operation.Less:
            case Operation.LessOrEqual:
            case Operation.Greater:
            case Operation.GreaterOrEqual:
                return typeof(bool);

            case Operation.Mul:
            {
                if (_operand0?.Type == typeof(TimeSpan)
                    && _operand1?.EmitNodes?.Count is 1 && _operand1.EmitNodes[0] is Constant { ResultType.Name: nameof(Int32) or nameof(Int64) })
                {
                    var t = _operand0;
                    _operand0 = _operand1;
                    _operand1 = t;
                }

                if (_operand1?.Type == typeof(TimeSpan)
                    && _operand0?.EmitNodes?.Count is 1 && _operand0.EmitNodes[0] is Constant { ResultType.Name: nameof(Int32) or nameof(Int64) } c)
                {
                    if (_operand0.Type == typeof(int))
                        _operand0.EmitNodes[0] = new Constant(Convert.ChangeType(c.Value, typeof(long)));

                    return typeof(TimeSpan);
                }

                goto case Operation.Add;
            }
            case Operation.Add:
            case Operation.Div:
            case Operation.And:
            case Operation.AndNot:
            case Operation.Or:
            case Operation.Xor:
            {
                assertTypeEquals();
                return _operand0!.Type;
            }

            case Operation.LogicalAnd:
            case Operation.LogicalOr:
            {
                if (_operand0!.Type != typeof(bool)
                    || _operand1!.Type != typeof(bool))
                    throw new InvalidOperationException("incompatible type of operand");

                return typeof(bool);
            }

            default: throw new NotImplementedException();
        }
    }

    private void assertTypeEquals()
    {
        if (_operand0!.Type != _operand1!.Type)
            throw new InvalidOperationException("type mismatch (" + _operand0!.Type + ", " + _operand1!.Type + ")");
    }

    [Pure]
    public override string ToString()
    {
        if (EmitNodes is { Count: > 0 })
        {
            return EmitNodes[^1].ToString()!;
        }

        return $"{Type} {Operation}({Operand0}, {Operand1})";
    }
}
