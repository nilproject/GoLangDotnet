using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.Expressions;

namespace GoLangDotnet.Emitting;

internal record ExpressionEmitNode(ExpressionTreeNode Expression) : IEmitNode
{
    private static readonly MethodInfo _concat2MethodInfo
        = typeof(string).GetMethod("Concat", BindingFlags.Public | BindingFlags.Static, [typeof(object), typeof(object)])!;
    private static readonly MethodInfo _concat3MethodInfo
        = typeof(string).GetMethod("Concat", BindingFlags.Public | BindingFlags.Static, [typeof(object), typeof(object), typeof(object)])!;
    private static readonly MethodInfo _concat4MethodInfo
        = typeof(string).GetMethod("Concat", BindingFlags.Public | BindingFlags.Static, [typeof(object), typeof(object), typeof(object), typeof(object)])!;
    private static readonly MethodInfo _concatArrayMethodInfo
        = typeof(string).GetMethod("Concat", BindingFlags.Public | BindingFlags.Static, [typeof(object[])])!;

    public Type? ResultType => Expression.GetType();

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        emit(methodBuilder, generator, Expression);
    }

    private void emit(MethodBuilder methodBuilder, ILGenerator generator, ExpressionTreeNode expression)
    {
        if (expression.EmitNodes?.Count > 0)
        {
            foreach (var node in expression.EmitNodes)
                node.Emit(methodBuilder, generator);
        }
        else if (expression.Operation is Operation.Add
                && expression.Type == typeof(string))
        {
            var partsCount = countConcatParts(expression);

            if (partsCount > 4)
            {
                EmitHelpers.EmitPushConstant_I4(generator, partsCount);
                generator.Emit(OpCodes.Newarr, typeof(string));

                emitConcatParts(methodBuilder, generator, expression, true);

                generator.EmitCall(OpCodes.Call, _concatArrayMethodInfo, Type.EmptyTypes);
            }
            else
            {
                emitConcatParts(methodBuilder, generator, expression, false);

                var methodInfo = _concat2MethodInfo;
                switch (partsCount)
                {
                    case 3: methodInfo = _concat3MethodInfo; break;
                    case 4: methodInfo = _concat4MethodInfo; break;
                }

                generator.EmitCall(OpCodes.Call, _concatArrayMethodInfo, Type.EmptyTypes);
            }

            return;
        }
        else
        {
            emit(methodBuilder, generator, expression.Operand0!);
            emit(methodBuilder, generator, expression.Operand1!);
        }

        switch (expression.Operation)
        {
            case Operation.Add:
                generator.Emit(OpCodes.Add);
                break;

            case Operation.None: break;

            default: throw new NotImplementedException();
        }
    }

    private static int countConcatParts(ExpressionTreeNode expressionTreeNode)
    {
        if (expressionTreeNode.Operand0 is null)
            return 1;

        return countConcatParts(expressionTreeNode.Operand0)
               + countConcatParts(expressionTreeNode.Operand1!);
    }

    private static void emitConcatParts(MethodBuilder methodBuilder, ILGenerator generator, ExpressionTreeNode expressionTreeNode, bool withArray)
    {
        if (expressionTreeNode.Operand0 is not null)
        {
            emitConcatParts(methodBuilder, generator, expressionTreeNode.Operand0, withArray);
            emitConcatParts(methodBuilder, generator, expressionTreeNode.Operand1!, withArray);
        }
        else
        {
            if (withArray)
                generator.Emit(OpCodes.Dup);

            foreach (var node in expressionTreeNode.EmitNodes!)
                node.Emit(methodBuilder, generator);
        }
    }
}
