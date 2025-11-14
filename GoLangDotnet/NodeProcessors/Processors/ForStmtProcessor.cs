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
    public override IEnumerable<IEmitNode> Build(Parser.TreeNode treeNode, FunctionContext function)
    {
        var emitNodes = new List<IEmitNode>();

        using (scopesManager.NewScope())
        using (LexicalScopeEmitNode.Scope(scopesManager.Scope, function, emitNodes))
        {
            var exitLabel = new LabelEmitNode();
            var repeatLabel = new LabelEmitNode();

            switch (treeNode.Children[1].Name)
            {
                case "Block":
                {
                    emitNodes.Add(repeatLabel);
                    emitNodes.AddRange(processors.Build(treeNode.Children[1], function));
                    emitNodes.Add(new SingleOpcodeEmitNode(OpCodes.Br, repeatLabel));
                    break;
                }

                case "ForClause":
                {
                    var forClause = treeNode.Children[1];

                    var init = forClause["InitStmt"];
                    if (init is not null)
                        emitNodes.AddRange(processors.Build(init, function));

                    emitNodes.Add(repeatLabel);

                    var condition = forClause["Condition"];
                    if (condition is not null)
                        addCondition(function, emitNodes, exitLabel, condition);

                    emitNodes.AddRange(processors.Build(treeNode["Block"]!, function));

                    var post = forClause["PostStmt"];
                    if (post is not null)
                        emitNodes.AddRange(processors.Build(post, function));

                    emitNodes.Add(new SingleOpcodeEmitNode(OpCodes.Br, repeatLabel));
                    emitNodes.Add(exitLabel);

                    break;
                }

                case "Condition":
                {
                    emitNodes.Add(repeatLabel);

                    addCondition(function, emitNodes, exitLabel, treeNode["Condition"]!);

                    emitNodes.AddRange(processors.Build(treeNode["Block"]!, function));

                    emitNodes.Add(new SingleOpcodeEmitNode(OpCodes.Br, repeatLabel));
                    emitNodes.Add(exitLabel);

                    break;
                }

                case "RangeClause":
                {
                    var rangeClouse = treeNode.Children[1]!;
                    emitNodes.AddRange(processors.Build(rangeClouse["Expression"]!, function));

                    var assignmentToNewVars = rangeClouse[":="] is not null;

                    var receivers = assignmentToNewVars
                        ? Utils.EnumerateIdentifiers(rangeClouse.Children[0]).ToArray()
                        : Utils.EnumerateExpressionList(rangeClouse.Children[0]).ToArray();

                    MethodInfo? getEnumMethod = null;

                    if (emitNodes[^1].ResultType == typeof(string))
                    {
                        if (receivers.Length == 2)
                            getEnumMethod = typeof(InternalFunctions).GetMethod(nameof(InternalFunctions.GetStringEnumerator))!;
                        else
                        {
                            emitNodes.Add(new GetPropertyEmitNode(typeof(string).GetProperty(nameof(string.Length))!));
                            getEnumMethod = typeof(InternalFunctions).GetMethod(nameof(InternalFunctions.GetIntEnumerator))!;
                        }
                    }
                    else if (emitNodes[^1].ResultType == typeof(int))
                    {
                        getEnumMethod = typeof(InternalFunctions).GetMethod(nameof(InternalFunctions.GetIntEnumerator))!;
                    }
                    else
                        getEnumMethod = emitNodes[^1].ResultType.GetMethod(nameof(IEnumerable.GetEnumerator));

                    if (getEnumMethod is null)
                        throw new InvalidOperationException("Type " + emitNodes[^1].ResultType + " has no method " + nameof(IEnumerable.GetEnumerator));

                    const BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                    var moveNextMethod = getEnumMethod.ReturnType.GetMethod(nameof(IEnumerator.MoveNext))
                                      ?? getEnumMethod.ReturnType.GetMethods(bindingFlags).FirstOrDefault(x => x.Name.EndsWith("." + nameof(IEnumerator.MoveNext)))
                                      ?? (getEnumMethod.ReturnType.IsAssignableTo(typeof(IEnumerator)) ? typeof(IEnumerator).GetMethod(nameof(IEnumerator.MoveNext)) : null);

                    var getCurrentMethod = getEnumMethod.ReturnType.GetMethod("get_" + nameof(IEnumerator.Current))
                                   ?? getEnumMethod.ReturnType.GetMethods(bindingFlags).FirstOrDefault(x => x.Name.EndsWith("get_" + nameof(IEnumerator.Current)));

                    var disposeMethod = getEnumMethod.ReturnType.GetMethod(nameof(IDisposable.Dispose), bindingFlags)
                                     ?? getEnumMethod.ReturnType.GetMethods(bindingFlags).FirstOrDefault(x => x.Name.EndsWith(nameof(IDisposable.Dispose)));

                    if (moveNextMethod is null || getCurrentMethod is null)
                        throw new InvalidOperationException("Enumerable protocol is not implemented for type " + getEnumMethod.ReturnType);

                    var boxed = false;
                    if (disposeMethod?.IsPrivate is true)
                    {
                        boxed = true;
                        disposeMethod = typeof(IDisposable).GetMethod(nameof(IDisposable.Dispose))!;
                    }

                    if (boxed || moveNextMethod.IsPrivate)
                    {
                        boxed = true;
                        moveNextMethod = typeof(IEnumerator).GetMethod(nameof(IEnumerator.MoveNext))!;
                    }

                    if (boxed || getCurrentMethod.IsPrivate)
                    {
                        boxed = true;
                        if (getCurrentMethod.ReturnType == typeof(object))
                            getCurrentMethod = typeof(IEnumerator).GetMethod("get_" + nameof(IEnumerator.Current))!;
                        else
                            getCurrentMethod = typeof(IEnumerator<>).MakeGenericType(getCurrentMethod.ReturnType).GetMethod("get_" + nameof(IEnumerator.Current))!;

                        if (moveNextMethod.ReflectedType != typeof(IEnumerator))
                            moveNextMethod = typeof(IEnumerator).GetMethod(nameof(IEnumerator.MoveNext))!;

                        if (disposeMethod is not null && disposeMethod.ReflectedType != typeof(IDisposable))
                            disposeMethod = typeof(IDisposable).GetMethod(nameof(IDisposable.Dispose))!;
                    }

                    if (moveNextMethod is null || getCurrentMethod is null)
                        throw new InvalidOperationException("Enumerable protocol is not implemented for type " + getEnumMethod.ReturnType);

                    var isKvp = getCurrentMethod!.ReturnType.IsConstructedGenericType && getCurrentMethod!.ReturnType.GetGenericTypeDefinition() == typeof(KeyValuePair<,>);
                    var isTuple = getCurrentMethod!.ReturnType.GetInterfaces().Contains(typeof(ITuple));

                    var sourceTypes = isTuple || isKvp
                        ? getCurrentMethod!.ReturnType.GetGenericArguments()
                        : [getCurrentMethod!.ReturnType];

                    if (sourceTypes.Length < receivers.Length)
                        throw new InvalidOperationException("To many receivers for RangeClouse");

                    var enumVarName = "<enumerator>" + getEnumMethod.ReturnType.FullName;
                    Variable? enumeratorVar = null;
                    for (var i = 0; ; i++)
                    {
                        if (scopesManager.ResolveEntity(enumVarName + "." + i) is null)
                        {
                            enumVarName += "." + i;
                            enumeratorVar = new Variable(enumVarName, boxed ? typeof(object) : getEnumMethod.ReturnType, function);
                            scopesManager.Scope.Entities[enumVarName] = enumeratorVar;
                            break;
                        }
                    }

                    emitNodes.Add(new CallEmitNode(getEnumMethod));

                    if (boxed)
                        emitNodes.Add(new SingleOpcodeEmitNode(OpCodes.Box, getEnumMethod.ReturnType));

                    emitNodes.Add(new StoreVariableEmitNode(enumeratorVar));

                    var startOfTryCatchIndex = emitNodes.Count;
                    var stateLabelsCount = function.StateMachine?.ResumeLabels.Count ?? 0;

                    using var tryFinallyScope = disposeMethod is null ? default : TryCatchFinallyBlockEmitNode.Scope(emitNodes);

                    emitNodes.Add(repeatLabel);

                    emitNodes.Add(new LoadVariableEmitNode(enumeratorVar, !boxed && getEnumMethod.ReturnType.IsValueType));
                    emitNodes.Add(new CallEmitNode(moveNextMethod));
                    emitNodes.Add(new SingleOpcodeEmitNode(OpCodes.Brfalse, exitLabel));
                    emitNodes.Add(new LoadVariableEmitNode(enumeratorVar, !boxed && getEnumMethod.ReturnType.IsValueType));
                    emitNodes.Add(new CallEmitNode(getCurrentMethod));

                    if (isKvp)
                        emitNodes.Add(new ReLoadValueEmitNode(getCurrentMethod.ReturnType, true));

                    if (assignmentToNewVars)
                    {
                        for (var i = 0; i < receivers.Length; i++)
                        {
                            if (i < receivers.Length - 1)
                                emitNodes.Add(new SingleOpcodeEmitNode(OpCodes.Dup));

                            if (isTuple || isKvp)
                                extractValueFromTuple(emitNodes, getCurrentMethod!.ReturnType, i);

                            var variable = new Variable(receivers[i].Value, sourceTypes[i], function);
                            scopesManager.Scope.Entities.Add(variable.Name, variable);

                            emitNodes.Add(new StoreVariableEmitNode(variable));
                        }
                    }
                    else
                        throw new NotImplementedException();

                    emitNodes.AddRange(processors.Build(treeNode["Block"]!, function));

                    emitNodes.Add(new SingleOpcodeEmitNode(OpCodes.Br, repeatLabel));

                    emitNodes.Add(exitLabel);

                    if (disposeMethod is not null)
                    {
                        tryFinallyScope.Finally();

                        emitNodes.Add(new LoadVariableEmitNode(enumeratorVar, !boxed && getEnumMethod.ReturnType.IsValueType));
                        emitNodes.Add(new CallEmitNode(disposeMethod));
                    }

                    if (function.StateMachine?.ResumeLabels.Count > stateLabelsCount)
                    {
                        throw new NotImplementedException();
                    }

                    break;
                }

                default: throw new NotImplementedException();
            }
        }

        return emitNodes;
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
        return processors.CheckReturnPresence(treeNode.Children[^2])
            && processors.CheckReturnPresence(treeNode.Children[^1].Children[^1]);
    }
}
