using System.Collections;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using GoLang.StandardLibrary;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class ForStmtProcessor(ProcessorsRepository processors, ScopesManager scopesManager) : StatementProcessor
{
    private static readonly MethodInfo _baseMoveNextMethod = typeof(IEnumerator).GetMethod(nameof(IEnumerator.MoveNext))!;
    private static readonly PropertyInfo _baseCurrentProp = typeof(IEnumerator).GetProperty(nameof(IEnumerator.Current))!;
    private static readonly MethodInfo _baseDisposeMethod = typeof(IDisposable).GetMethod(nameof(IDisposable.Dispose))!;

    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext method)
    {
        var result = new List<IEmitNode>();

        var exitLabel = new LabelEmitNode();
        var repeatLabel = new LabelEmitNode();

        switch (treeNode.Children[1].Name)
        {
            case "ForClause":
            {
                var forClause = treeNode.Children[1];

                var init = forClause["InitStmt"];
                if (init is not null)
                    result.AddRange(processors.Build(init, method));

                result.Add(repeatLabel);

                var condition = forClause["Condition"];
                if (condition is not null)
                    addCondition(method, result, exitLabel, condition);

                result.AddRange(processors.Build(treeNode["Block"]!, method));

                var post = forClause["PostStmt"];
                if (post is not null)
                    result.AddRange(processors.Build(post, method));

                result.Add(new SingleOpcodeEmitNode(OpCodes.Br, repeatLabel));
                result.Add(exitLabel);

                break;
            }

            case "Condition":
            {
                result.Add(repeatLabel);

                addCondition(method, result, exitLabel, treeNode["Condition"]!);

                result.AddRange(processors.Build(treeNode["Block"]!, method));

                result.Add(new SingleOpcodeEmitNode(OpCodes.Br, repeatLabel));
                result.Add(exitLabel);

                break;
            }

            case "RangeClause":
            {
                var rangeClouse = treeNode.Children[1]!;
                result.AddRange(processors.Build(rangeClouse["Expression"]!, method));

                var assignmentToNewVars = rangeClouse[":="] is not null;

                var receivers = assignmentToNewVars
                    ? Utils.EnumerateIdentifiers(rangeClouse.Children[0]).ToArray()
                    : Utils.EnumerateExpressionList(rangeClouse.Children[0]).ToArray();

                MethodInfo? getEnumMethod = null;

                if (result[^1].ResultType == typeof(string))
                {
                    if (receivers.Length == 2)
                        getEnumMethod = typeof(InternalFunctions).GetMethod(nameof(InternalFunctions.GetStringEnumerator))!;
                    else
                    {
                        result.Add(new PropertyEmitNode(typeof(string).GetProperty(nameof(string.Length))!, PropertyEmitMode.Get));
                        getEnumMethod = typeof(InternalFunctions).GetMethod(nameof(InternalFunctions.GetIntEnumerator))!;
                    }
                }
                else if (result[^1].ResultType == typeof(int))
                {
                    getEnumMethod = typeof(InternalFunctions).GetMethod(nameof(InternalFunctions.GetIntEnumerator))!;
                }
                else
                    throw new NotImplementedException();

                var moveNextMethod = getEnumMethod.ReturnType.GetMethod(nameof(IEnumerator.MoveNext))! ?? _baseMoveNextMethod;
                var currentProp = getEnumMethod.ReturnType.GetProperty(nameof(IEnumerator.Current))! ?? _baseCurrentProp;

                var isKvp = currentProp!.PropertyType.IsConstructedGenericType && currentProp!.PropertyType.GetGenericTypeDefinition() == typeof(KeyValuePair<,>);
                var isTuple = currentProp!.PropertyType.GetInterfaces().Contains(typeof(ITuple));

                var targetTypes = isTuple || isKvp
                    ? currentProp!.PropertyType.GetGenericArguments()
                    : [currentProp!.PropertyType];

                var enumVarName = "<enumerator>" + getEnumMethod.ReturnType.FullName;
                var enumeratorVar =
                    scopesManager.ResolveEntity(enumVarName) as Variable
                    ?? (scopesManager.Scope.Entities[enumVarName] = new Variable(enumVarName, getEnumMethod.ReturnType, method));
                result.Add(new CallEmitNode(getEnumMethod));
                result.Add(new StoreVariableEmitNode(enumeratorVar));

                using (var tryFinallyScope = TryCatchFinallyBlockEmitNode.Scope(result))
                {
                    result.Add(repeatLabel);

                    result.Add(new LoadVariableEmitNode(enumeratorVar, getEnumMethod.ReturnType.IsValueType));
                    result.Add(new CallEmitNode(moveNextMethod));

                    result.Add(new SingleOpcodeEmitNode(OpCodes.Brfalse, exitLabel));

                    result.Add(new LoadVariableEmitNode(enumeratorVar, getEnumMethod.ReturnType.IsValueType));
                    result.Add(new CallEmitNode(currentProp.GetMethod!));

                    if (isKvp)
                    {
                        var tempVarName = "<temp>" + currentProp.PropertyType.FullName;
                        var tempVar =
                                scopesManager.ResolveEntity(tempVarName) as Variable
                                ?? (scopesManager.Scope.Entities[tempVarName] = new Variable(tempVarName, currentProp.PropertyType, method));
                        result.Add(new StoreVariableEmitNode(tempVar));
                        result.Add(new LoadVariableEmitNode(tempVar, true));
                    }

                    if (assignmentToNewVars)
                    {
                        if (receivers.Length == 1)
                        {
                            if (isTuple || isKvp)
                                extractValueFromTuple(result, currentProp!.PropertyType, 0);

                            var variable = new Variable(receivers[0].Value, targetTypes[0], method);
                            scopesManager.Scope.Entities.Add(variable.Name, variable);

                            result.Add(new StoreVariableEmitNode(variable));
                        }
                        else if (receivers.Length == 2)
                        {
                            result.Add(new SingleOpcodeEmitNode(OpCodes.Dup));

                            if (isTuple || isKvp)
                                extractValueFromTuple(result, currentProp!.PropertyType, 0);

                            var variable = new Variable(receivers[0].Value, targetTypes[0], method);
                            scopesManager.Scope.Entities.Add(variable.Name, variable);

                            result.Add(new StoreVariableEmitNode(variable));

                            if (isTuple || isKvp)
                                extractValueFromTuple(result, currentProp!.PropertyType, 1);

                            variable = new Variable(receivers[1].Value, targetTypes[1], method);
                            scopesManager.Scope.Entities.Add(variable.Name, variable);

                            result.Add(new StoreVariableEmitNode(variable));
                        }
                        else
                            throw new InvalidOperationException();
                    }
                    else
                        throw new NotImplementedException();

                    result.AddRange(processors.Build(treeNode["Block"]!, method));

                    result.Add(new SingleOpcodeEmitNode(OpCodes.Br, repeatLabel));

                    result.Add(exitLabel);

                    tryFinallyScope.Finally();

                    result.Add(new LoadVariableEmitNode(enumeratorVar, getEnumMethod.ReturnType.IsValueType));
                    result.Add(new CallEmitNode(getEnumMethod.ReturnType.GetMethod(nameof(IDisposable.Dispose)) ?? _baseDisposeMethod));
                }

                break;
            }

            default: throw new NotImplementedException();
        }

        return result;
    }

    private static void extractValueFromTuple(List<IEmitNode> result, Type enumValueType, int itemIndex)
    {
        if (enumValueType.IsValueType)
        {
            if (enumValueType.Name.StartsWith(nameof(KeyValuePair<,>)))
                result.Add(new CallEmitNode(enumValueType.GetProperties()[itemIndex].GetMethod!));
            else
                result.Add(new SingleOpcodeEmitNode(OpCodes.Ldfld, enumValueType.GetFields()[itemIndex]));
        }
        else
            result.Add(new CallEmitNode(enumValueType.GetProperties()[itemIndex].GetMethod!));
    }

    private void addCondition(FunctionContext method, List<IEmitNode> result, LabelEmitNode exitLabel, Parser.TreeNode condition)
    {
        result.AddRange(processors.Build(condition, method));
        if (result[^1] is SingleOpcodeEmitNode singleOpcode)
        {
            var alterOpcode = EmitHelpers.AlternateComapreOpcodeToBranchOpcode(singleOpcode.OpCode);
            if (alterOpcode.HasValue)
                result[^1] = new SingleOpcodeEmitNode(alterOpcode.Value, exitLabel);
            else
                result.Add(new SingleOpcodeEmitNode(OpCodes.Brfalse_S, exitLabel));
        }
        else
            result.Add(new SingleOpcodeEmitNode(OpCodes.Brfalse_S, exitLabel));
    }

    public override bool CheckReturnPresence(Parser.TreeNode treeNode, ProcessorsRepository processors)
    {
        if (treeNode.Children[^1].FragmentName != "ElseStmt")
            return false;

        return processors.CheckReturnPresence(treeNode.Children[^2])
            && processors.CheckReturnPresence(treeNode.Children[^1].Children[^1]);
    }
}
