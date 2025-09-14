using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using GoLangDotnet.NodeProcessors.Processors;
using NiL.PG;

namespace GoLangDotnet.Expressions;

internal class ExpressionTreeNode
{
    private readonly Type? _type;
    private readonly Operation _operation;
    private readonly IList<IEmitNode>? _emitNodes;
    private readonly ExpressionTreeNode? _operand0;
    private readonly ExpressionTreeNode? _operand1;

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

            case Operation.Add:
            case Operation.Mul:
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

    //public void UnrollExpression(
    //    List<IEmitNode> result,
    //    Type? expectedType)
    //{
    //    if (Operand0 != null)
    //    {
    //        Operand0.UnrollExpression(result, Operand1!.GetResultType());
    //        Operand1.UnrollExpression(result, Operand0.GetResultType());
    //    }
    //    else
    //    {
    //        EmitNodes[^1].ExpectedType = expectedType;
    //        result.AddRange(EmitNodes);
    //    }
    //}

    //private Type emitExpression(ILGenerator generator, ExpressionTreeNode expressionTree, Type? expectedType)
    //{
    //    Type? resultType = null;
    //    if (expressionTree.Operand0 != null)
    //    {
    //        //var valueType = selectOperationType(expressionTree.Operation.Value)

    //        resultType = selectOperationType(
    //            expressionTree.Operation.Value,
    //            emitExpression(generator, expressionTree.Operand0),
    //            emitExpression(generator, expressionTree.Operand1));

    //        emitOperation(generator, resultType, expressionTree.Operation.Value);
    //    }
    //    else
    //    {

    //    }
    //}

    //private static Type? selectOperationType(string operation, Type? leftType, Type? nextType)
    //{
    //    if (leftType == typeof(string) || nextType == typeof(string))
    //    {
    //        if (operation != "+")
    //            throw new InvalidOperationException("Incompatible operation type");
    //        return typeof(string);
    //    }

    //    if (_operatorInfo[op(operation)] is 1 or 2 or 3)
    //    {
    //        return typeof(bool);
    //    }

    //    throw new NotImplementedException();
    //}

    //private void emitOperation(ILGenerator generator, Type? operationType, string op)
    //{
    //    switch (op)
    //    {
    //        case "+":
    //        {
    //            if (operationType == typeof(string))
    //            {
    //                generator.EmitCall(OpCodes.Call, _concatMethodInfo, null);
    //            }
    //            else
    //                throw new NotImplementedException();
    //            break;
    //        }

    //        default: throw new NotImplementedException();
    //    }
    //}


}
