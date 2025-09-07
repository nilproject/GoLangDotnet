using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.NodeCompilers.Expressions;
using NiL.PG;

namespace GoLangDotnet.NodeCompilers.Statements;

internal class ExpressionProcessor : StatementProcessor
{
    private static readonly MethodInfo _concatMethodInfo = typeof(string).GetMethod("Concat", BindingFlags.Public | BindingFlags.Static, [typeof(object), typeof(object)])!;

    private static readonly sbyte[] _operatorGroup;

    static int op(string op) => op.Length == 1 ? op[0] : op[0] * 0x80 + op[1];

    static ExpressionProcessor()
    {
        _operatorGroup = new sbyte[op("||") + 1];

        _operatorGroup[op("*")] = 5;
        _operatorGroup[op("/")] = 5;
        _operatorGroup[op("%")] = 5;
        _operatorGroup[op("<<")] = 5;
        _operatorGroup[op(">>")] = 5;
        _operatorGroup[op("&")] = 5;
        _operatorGroup[op("&^")] = 5;

        _operatorGroup[op("+")] = 4;
        _operatorGroup[op("-")] = 4;
        _operatorGroup[op("|")] = 4;
        _operatorGroup[op("^")] = 4;

        _operatorGroup[op("==")] = 3;
        _operatorGroup[op("!=")] = 3;
        _operatorGroup[op("<")] = 3;
        _operatorGroup[op("<=")] = 3;
        _operatorGroup[op(">")] = 3;
        _operatorGroup[op(">=")] = 3;

        _operatorGroup[op("&&")] = 2;

        _operatorGroup[op("||")] = 1;
    }

    public override Type? Build(
        Parser.TreeNode treeNode,
        FunctionContext method,
        ScopesManager entityResolver,
        ProcessorsRepository builders,
        Type? expectedValueType)
    {
        if (treeNode.Children.Count is 1 && treeNode.Children[0].FragmentName is "UnaryExpr")
            return builders.Build(treeNode.Children[0], method, entityResolver, expectedValueType);

        var operationsStack = new Stack<string>();
        Type? operationType = null;
        var generator = (method.ClrMethodInfo as MethodBuilder)!.GetILGenerator();
        while (treeNode.Children.Count > 1)
        {
            var currentOpGroup = _operatorGroup[op(treeNode.Children[1].Value)];
            while (operationsStack.Count > 0 && _operatorGroup[op(operationsStack.Peek())] >= currentOpGroup)
            {
                var op = operationsStack.Pop();

                emitOperation(generator, operationType, op);
            }

            operationsStack.Push(treeNode.Children[1].Value);

            operationType = selectOperationType(treeNode.Children[1].Value, operationType, builders.Build(treeNode.Children[0], method, entityResolver, operationType));

            treeNode = treeNode.Children[2];
        }

        operationType = selectOperationType(operationsStack.Peek(), operationType, builders.Build(treeNode.Children[0], method, entityResolver, operationType));

        while (operationsStack.Count > 0)
            emitOperation(generator, operationType, operationsStack.Pop());

        return operationType;
    }

    private static Type? selectOperationType(string operation, Type? operationType, Type? nextType)
    {
        if ((operationType ?? nextType) == typeof(string))
        {
            if (operation != "+")
                throw new InvalidOperationException("Incompatible operation type");
            return typeof(string);
        }

        throw new NotImplementedException();
    }

    private void emitOperation(ILGenerator generator, Type? operationType, string op)
    {
        switch (op)
        {
            case "+":
            {
                if (operationType == typeof(string))
                {
                    generator.EmitCall(OpCodes.Call, _concatMethodInfo, null);
                }
                else
                    throw new NotImplementedException();
                break;
            }

            default: throw new NotImplementedException();
        }
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors) => false;
}
