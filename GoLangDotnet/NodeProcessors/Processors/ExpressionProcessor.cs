using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using GoLangDotnet.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class ExpressionProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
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

    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method)
    {
        if (treeNode.Children.Count is 1 && treeNode.Children[0].FragmentName is "UnaryExpr")
            return processors.Build(treeNode.Children[0], method);

        var operationsStack = new Stack<(Operation id, byte priority)>();
        var expressionStack = new Stack<ExpressionTreeNode>();
        var rightAst = treeNode;
        while (rightAst.Children.Count > 1)
        {
            var currentOpGroup = _operatorInfo[op(rightAst.Children[1].Value)].priority;
            while (operationsStack.Count > 0 && operationsStack.Peek().priority >= currentOpGroup)
            {
                var prevOperation = operationsStack.Pop();
                var operand = expressionStack.Pop();
                expressionStack.Push(new(prevOperation.id, null, expressionStack.Pop(), operand));
            }

            expressionStack.Push(new(Operation.None, [..processors.Build(rightAst.Children[0], method)], null, null));
            operationsStack.Push(_operatorInfo[op(rightAst.Children[1].Value)]);

            rightAst = rightAst.Children[2];
        }

        var rightOperand = new ExpressionTreeNode(Operation.None, [..processors.Build(rightAst, method)], null, null);
        while (operationsStack.Count > 0)
        {
            var prevOperation = operationsStack.Pop();
            rightOperand = new(prevOperation.id, null, expressionStack.Pop(), rightOperand);
        }

        return [new ExpressionEmitNode(rightOperand)];
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
