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
    private static readonly MethodInfo _moveNextMethod = typeof(IEnumerator).GetMethod(nameof(IEnumerator.MoveNext))!;
    private static readonly PropertyInfo _currentProp = typeof(IEnumerator).GetProperty(nameof(IEnumerator.Current))!;
    private static readonly MethodInfo _disposeMethod = typeof(IDisposable).GetMethod(nameof(IDisposable.Dispose))!;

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

                if (result[^1].ResultType == typeof(string))
                {
                    var getEnumMethod = typeof(InternalFunctions).GetMethod(nameof(InternalFunctions.GetStringEnumerator))!;

                    var enumValueType = getEnumMethod.ReturnType.GetProperty(nameof(IEnumerator.Current))!.PropertyType;
                    var isTuple = enumValueType.GetInterfaces().Contains(typeof(ITuple));

                    var targetTypes = isTuple
                        ? enumValueType.GetGenericArguments()
                        : [enumValueType];

                    var enumeratorVar = new Variable("<string_enum>", getEnumMethod.ReturnType, method);
                    result.Add(new CallEmitNode(getEnumMethod));
                    result.Add(new StoreVariableEmitNode(enumeratorVar));

                    using (var tryFinallyScope = TryCatchFinallyBlockEmitNode.Scope(result))
                    {
                        result.Add(repeatLabel);

                        result.Add(new LoadVariableEmitNode(enumeratorVar));
                        result.Add(new CallEmitNode(_moveNextMethod));

                        result.Add(new SingleOpcodeEmitNode(OpCodes.Brfalse, exitLabel));

                        result.Add(new LoadVariableEmitNode(enumeratorVar));
                        result.Add(new CallEmitNode(_currentProp.GetMethod!));

                        if (assignmentToNewVars)
                        {
                            var identifiers = Utils.EnumerateIdentifiers(rangeClouse.Children[0]).ToArray();

                            if (identifiers.Length == 1)
                            {
                                if (isTuple)
                                {
                                    extractValueFromTuple(result, enumValueType, 0);
                                }

                                var variable = new Variable(identifiers[0].Value, targetTypes[0], method);
                                result.Add(new StoreVariableEmitNode(variable));
                            }
                            else if (identifiers.Length == 2)
                            {
                                result.Add(new SingleOpcodeEmitNode(OpCodes.Dup));

                                if (isTuple)
                                {
                                    extractValueFromTuple(result, enumValueType, 0);
                                }

                                var variable = new Variable(identifiers[0].Value, targetTypes[0], method);
                                scopesManager.Scope.Entities.Add(variable.Name, variable);

                                result.Add(new StoreVariableEmitNode(variable));

                                if (isTuple)
                                {
                                    extractValueFromTuple(result, enumValueType, 1);
                                }

                                variable = new Variable(identifiers[1].Value, targetTypes[1], method);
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

                        result.Add(new LoadVariableEmitNode(enumeratorVar));
                        result.Add(new CallEmitNode(_disposeMethod));
                    }

                    break;
                }

                // TODO: Enumerators
                throw new NotImplementedException();
            }

            default: throw new NotImplementedException();
        }

        return result;
    }

    private static void extractValueFromTuple(List<IEmitNode> result, Type enumValueType, int itemIndex)
    {
        if (enumValueType.IsValueType)
        {
            result.Add(new SingleOpcodeEmitNode(OpCodes.Unbox_Any, enumValueType));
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
