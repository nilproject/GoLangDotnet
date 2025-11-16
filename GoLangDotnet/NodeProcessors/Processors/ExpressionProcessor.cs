using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using GoLangDotnet.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class ExpressionProcessor(ProcessorsRepository processors) : StatementProcessor
{
    private static readonly (Operation id, byte priority)[] _operatorInfo;

    static int op(string op) => op.Length == 1 ? op[0] : op[0] * 0x80 + op[1];

    static ExpressionProcessor()
    {
        _operatorInfo = new (Operation id, byte priority)[op("||") + 1];

        _operatorInfo[op("*")] = (Operation.Mul, 5);
        _operatorInfo[op("/")] = (Operation.Div, 5);
        _operatorInfo[op("%")] = (Operation.Mod, 5);
        _operatorInfo[op("<<")] = (Operation.ShiftLeft, 5);
        _operatorInfo[op(">>")] = (Operation.ShiftRight, 5);
        _operatorInfo[op("&")] = (Operation.And, 5);
        _operatorInfo[op("&^")] = (Operation.AndNot, 5);

        _operatorInfo[op("+")] = (Operation.Add, 4);
        _operatorInfo[op("-")] = (Operation.Subtract, 4);
        _operatorInfo[op("|")] = (Operation.Or, 4);
        _operatorInfo[op("^")] = (Operation.Xor, 4);

        _operatorInfo[op("==")] = (Operation.Equal, 3);
        _operatorInfo[op("!=")] = (Operation.NotEqual, 3);
        _operatorInfo[op("<")] = (Operation.Less, 3);
        _operatorInfo[op("<=")] = (Operation.LessOrEqual, 3);
        _operatorInfo[op(">")] = (Operation.Greater, 3);
        _operatorInfo[op(">=")] = (Operation.GreaterOrEqual, 3);

        _operatorInfo[op("&&")] = (Operation.LogicalAnd, 2);

        _operatorInfo[op("||")] = (Operation.LogicalOr, 1);
    }

    //public override bool Prepare(Parser.TreeNode treeNode, Scope scope)
    //{
    //    if (treeNode.Children.Length == 1 && treeNode.Children[0].FragmentName is "UnaryExpr")
    //        return processors.Prepare(treeNode.Children[0], scope);

    //    var result = false;
    //    var rightAst = treeNode;
    //    while (rightAst.Children.Length > 1)
    //    {
    //        result |= processors.Prepare(rightAst.Children[0], scope);
    //        rightAst = rightAst.Children[2];
    //    }

    //    result |= processors.Prepare(rightAst, scope);
    //    return result;
    //}

    public override IEnumerable<IEmitNode> BuildEmitNodes(Parser.TreeNode treeNode, Scope scope)
    {
        if (treeNode.Children.Length == 1 && treeNode.Children[0].FragmentName is "UnaryExpr")
            return processors.BuildEmitNodes(treeNode.Children[0], scope);

        var operationsStack = new Stack<(Operation id, byte priority)>();
        var expressionStack = new Stack<ExpressionTreeNode>();
        var rightAst = treeNode;
        while (rightAst.Children.Length > 1)
        {
            var currentOpGroup = _operatorInfo[op(rightAst.Children[1].Value)].priority;
            while (operationsStack.Count > 0 && operationsStack.Peek().priority >= currentOpGroup)
            {
                var prevOperation = operationsStack.Pop();
                var operand = expressionStack.Pop();
                expressionStack.Push(new(prevOperation.id, null, expressionStack.Pop(), operand));
            }

            expressionStack.Push(new(Operation.None, [.. processors.BuildEmitNodes(rightAst.Children[0], scope)], null, null));
            operationsStack.Push(_operatorInfo[op(rightAst.Children[1].Value)]);

            rightAst = rightAst.Children[2];
        }

        var rightOperand = new ExpressionTreeNode(Operation.None, [.. processors.BuildEmitNodes(rightAst, scope)], null, null);
        while (operationsStack.Count > 0)
        {
            var prevOperation = operationsStack.Pop();
            rightOperand = new(prevOperation.id, null, expressionStack.Pop(), rightOperand);
        }

        return [.. emitNodes(rightOperand)];
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;

    private static readonly MethodInfo _concat2MethodInfo
        = typeof(string).GetMethod("Concat", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(string)])!;
    private static readonly MethodInfo _concat3MethodInfo
        = typeof(string).GetMethod("Concat", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(string), typeof(string)])!;
    private static readonly MethodInfo _concat4MethodInfo
        = typeof(string).GetMethod("Concat", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(string), typeof(string), typeof(string)])!;
    private static readonly MethodInfo _concatArrayMethodInfo
        = typeof(string).GetMethod("Concat", BindingFlags.Public | BindingFlags.Static, [typeof(string[])])!;

    private static IEnumerable<IEmitNode> emitNodes(ExpressionTreeNode expression)
    {
        Type? operandType = null;

        if (expression.EmitNodes?.Count > 0)
        {
            foreach (var node in expression.EmitNodes)
            {
                operandType = node.ResultType;
                yield return node;
            }
        }
        else if (expression.Operation is Operation.Add
                && expression.Type == typeof(string))
        {
            var partsCount = countConcatParts(expression);

            if (partsCount > 4)
            {
                yield return new NewArrayEmitNode(typeof(string), partsCount);

                foreach (var node in emitConcatParts(expression, true))
                    yield return node;

                yield return new CallEmitNode(_concatArrayMethodInfo);
            }
            else
            {
                foreach (var node in emitConcatParts(expression, false))
                    yield return node;

                var methodInfo = _concat2MethodInfo;
                switch (partsCount)
                {
                    case 3: methodInfo = _concat3MethodInfo; break;
                    case 4: methodInfo = _concat4MethodInfo; break;
                }

                yield return new CallEmitNode(methodInfo);
            }

            yield break;
        }
        else
        {
            foreach (var node in emitNodes(expression.Operand0!).Concat(emitNodes(expression.Operand1!)))
            {
                operandType = node.ResultType;
                yield return node;
            }
        }

        switch (expression.Operation)
        {
            case Operation.Add:
                yield return new SingleOpcodeEmitNode(OpCodes.Add);
                break;

            case Operation.Mul:
            {
                if (expression.Operand1?.Type == typeof(TimeSpan))
                {
                    yield return new ReLoadValueEmitNode(typeof(TimeSpan), true);
                    yield return new GetPropertyEmitNode(typeof(TimeSpan).GetProperty(nameof(TimeSpan.Ticks))!);
                    yield return new SingleOpcodeEmitNode(OpCodes.Mul);
                    yield return new CallEmitNode(typeof(TimeSpan).GetConstructor([typeof(long)])!);
                }
                else
                    yield return new SingleOpcodeEmitNode(OpCodes.Mul);
                break;
            }

            case Operation.Equal:
                yield return new SingleOpcodeEmitNode(OpCodes.Ceq);
                break;

            case Operation.Less:
                if (operandType == typeof(sbyte)
                    || operandType == typeof(short)
                    || operandType == typeof(int)
                    || operandType == typeof(long)
                    || operandType == typeof(float)
                    || operandType == typeof(double))
                {
                    yield return new SingleOpcodeEmitNode(OpCodes.Clt);
                }
                else if (operandType == typeof(byte)
                    || operandType == typeof(ushort)
                    || operandType == typeof(char)
                    || operandType == typeof(uint)
                    || operandType == typeof(ulong))
                {
                    yield return new SingleOpcodeEmitNode(OpCodes.Clt_Un);
                }
                else throw new InvalidOperationException("Unsupported operand type for operation " + expression.Operation);
                break;

            case Operation.None: break;

            default: throw new NotImplementedException();
        }
    }

    private static int countConcatParts(ExpressionTreeNode expressionTreeNode)
    {
        if (expressionTreeNode.Operation == Operation.Add
            && expressionTreeNode.Operand0 is not null
            && expressionTreeNode.Operand0.Type == typeof(string)
            && expressionTreeNode.Operand1!.Type == typeof(string))
        {
            return countConcatParts(expressionTreeNode.Operand0)
               + countConcatParts(expressionTreeNode.Operand1!);
        }

        return 1;
    }

    private static IEnumerable<IEmitNode> emitConcatParts(ExpressionTreeNode expressionTreeNode, bool withArray)
    {
        if (expressionTreeNode.Operand0 is not null)
        {
            if (expressionTreeNode.Operation == Operation.Add
                && expressionTreeNode.Operand0.Type == typeof(string))
            {
                var nodes = emitConcatParts(expressionTreeNode.Operand0, withArray)
                    .Concat(emitConcatParts(expressionTreeNode.Operand1!, withArray));

                foreach (var node in nodes)
                    yield return node;
            }
            else
            {
                foreach (var node in emitNodes(expressionTreeNode))
                    yield return node;
            }
        }
        else
        {
            if (withArray)
            {
                yield return new SingleOpcodeEmitNode(OpCodes.Dup);
                yield return new Constant(0);
            }

            foreach (var node in expressionTreeNode.EmitNodes!)
                yield return node;

            if (withArray)
            {
                yield return new StoreArrayValueEmitNode(typeof(string));
            }
        }
    }
}
