using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class FunctionProcessor(ProcessorsRepository processors)
{
    private const MethodAttributes _methodAttributes = MethodAttributes.Static | MethodAttributes.Public | MethodAttributes.HideBySig;
    private const FieldAttributes _stateMachineFieldAttributes = FieldAttributes.RTSpecialName | FieldAttributes.Public;

    public bool Prepare(FunctionContext function, Scope scope)
    {
        var functionScope = new Scope(function, scope);
        return processors.Prepare(function.Ast!["Body"]!, functionScope);
    }

    public void Build(FunctionContext function, Scope scope)
    {
        var functionScope = new Scope(function, scope);

        foreach (var prm in function.ClrMethodInfo!.GetParameters())
            functionScope.Entities!.Add(prm.Name!, new(prm.Name!, prm.ParameterType, functionScope) { ClrParameterInfo = prm });

        if (function.ClrMethodInfo.ReturnParameter?.Name != null)
        {
            var prm = function.ClrMethodInfo.ReturnParameter;
            //var local = generator.DeclareLocal(prm.ParameterType);
            functionScope.Entities!.Add(prm.Name, new(prm.Name, prm.ParameterType, functionScope)
            {
                ClrParameterInfo = prm,
                //ClrLocalVariableInfo = local
            });
        }
        else
        {
            var result = function.Ast!["Signature\\Result"]?.Children[0];
            if (result?.FragmentName == "Parameters")
            {
                var resultParameters = Utils.EnumerateParametersList(result, functionScope).ToArray();
                foreach (var parameter in resultParameters)
                {
                    functionScope.Entities!.Add(
                        parameter.Name,
                        new(parameter.Name, parameter.Type, functionScope)
                        {
                            //ClrLocalVariableInfo = generator.DeclareLocal(parameter.Type)
                        });
                }

                if (resultParameters.Length > 1)
                {
                    functionScope.Entities!.Add("<temp_ret>", new("<temp_ret>", function.ReturnType, functionScope));
                }
            }
        }

        if (function.StateMachine != null)
        {
            var externScopeType = (function.ClrMethodInfo.DeclaringType as TypeBuilder)!.DefineNestedType(
#if DEBUG
                "__" + function.Name,
                TypeAttributes.RTSpecialName | TypeAttributes.Sealed | TypeAttributes.NestedPublic
#else
                    "<>" + function.Name,
                    TypeAttributes.RTSpecialName | TypeAttributes.Sealed | TypeAttributes.NotPublic
#endif
                );

            function.ExternScope = externScopeType;
            function.ExternScopeVariable = new("<>state", externScopeType, functionScope);
        }

        var emitNodes = processors.Build(function.Ast!["Body"]!, functionScope).ToArray();

        var methodBuilder = (function.ClrMethodInfo as MethodBuilder)!;
        var generator = methodBuilder.GetILGenerator();

        if (function.StateMachine != null)
        {
            var externScopeType = function.ExternScope;
            function.StateMachine.ContinueAction.ClrFieldInfo = externScopeType!.DefineField(function.StateMachine.ContinueAction.Name, function.StateMachine.ContinueAction.Type, _stateMachineFieldAttributes);
            function.StateMachine.StateIndex.ClrFieldInfo = externScopeType.DefineField(function.StateMachine.StateIndex.Name, function.StateMachine.StateIndex.Type, _stateMachineFieldAttributes);

            foreach (var tempVar in function.StateMachine.TempVariables)
                tempVar.ClrFieldInfo = externScopeType.DefineField(tempVar.Name, tempVar.Type, _stateMachineFieldAttributes);

            var implMethod = externScopeType.DefineMethod("Invoke", MethodAttributes.Public | MethodAttributes.HideBySig);

            {
                var ctor = externScopeType.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, null);
                var ctorIl = ctor.GetILGenerator();

                ctorIl.Emit(OpCodes.Ldarg_0);
                ctorIl.Emit(OpCodes.Dup);
                ctorIl.Emit(OpCodes.Dup);
                ctorIl.Emit(OpCodes.Ldc_I4, -1);
                ctorIl.Emit(OpCodes.Stfld, function.StateMachine.StateIndex.ClrFieldInfo);

                ctorIl.Emit(OpCodes.Ldftn, implMethod);
                ctorIl.Emit(OpCodes.Newobj, typeof(Action).GetConstructors()[0]);
                ctorIl.Emit(OpCodes.Stfld, function.StateMachine.ContinueAction.ClrFieldInfo);

                ctorIl.Emit(OpCodes.Ret);
            }

            implMethod.SetParameters(externScopeType);
            implMethod.DefineParameter(1, ParameterAttributes.None, "state");
            var statePrm = implMethod.GetParameters().Single();
            implMethod.SetParameters();
            function.ExternScopeVariable!.ClrParameterInfo = statePrm;

            var implGenerator = implMethod.GetILGenerator();

            for (int i = 0; i < emitNodes.Length; i++)
                emitNodes[i].Prepare(functionScope.Module!, emitNodes, implGenerator);

            function.StateMachine.SuspendLabel.Prepare(functionScope.Module!, emitNodes, implGenerator);

            foreach (var ent in functionScope.Entities)
            {
                ent.Value.ClrParameterInfo = null;
                ent.Value.ClrLocalVariableInfo = implGenerator.DeclareLocal(ent.Value.Type);
                ent.Value.ClrFieldInfo = externScopeType.DefineField("<var>" + ent.Key, ent.Value.Type, _stateMachineFieldAttributes);
            }

            //var restorePrmsEmitNode = new RestoreVariablesEmitNode(function.StateMachine, scope);
            //restorePrmsEmitNode.Prepare(functionScope.Module!, emitNodes, implGenerator);
            //restorePrmsEmitNode.Emit(implGenerator);

            static int updateLabelsIdsRange(StateLabelEmitNode stateLabelEmitNode, ref int idCounter)
            {
                if (stateLabelEmitNode.Children is null or { Count: 0 })
                {
                    stateLabelEmitNode.Id = idCounter++;
                }
                else
                {
                    foreach (var node in stateLabelEmitNode.Children)
                        updateLabelsIdsRange(node, ref idCounter);

                    stateLabelEmitNode.ChildrenIdRangeEnd = idCounter;
                }

                return idCounter;
            }

            EmitHelpers.EmitLoadPrm(implGenerator, statePrm);
            EmitHelpers.EmitLoadField(implGenerator, function.StateMachine.StateIndex.ClrFieldInfo);
            //implGenerator.Emit(OpCodes.Dup);

            var initRunLabel = implGenerator.DefineLabel();
            implGenerator.Emit(OpCodes.Ldc_I4_M1);
            implGenerator.Emit(OpCodes.Ceq);
            implGenerator.Emit(OpCodes.Brtrue, initRunLabel);

            int resumeLabelsIdCounter = 0;
            foreach (var label in function.StateMachine.ResumeLabels)
            {
                var endId = updateLabelsIdsRange(label, ref resumeLabelsIdCounter);
                //implGenerator.Emit(OpCodes.Dup);
                EmitHelpers.EmitLoadPrm(implGenerator, statePrm);
                EmitHelpers.EmitLoadField(implGenerator, function.StateMachine.StateIndex.ClrFieldInfo);
                implGenerator.Emit(OpCodes.Ldc_I4, endId);
                implGenerator.Emit(OpCodes.Clt);
                implGenerator.Emit(OpCodes.Brtrue, label.Label!.Value);
            }

            implGenerator.MarkLabel(initRunLabel);
            //implGenerator.Emit(OpCodes.Pop);

            for (int i = 0; i < emitNodes.Length; i++)
                emitNodes[i].Emit(implGenerator);

            //var stepOverLabel = implGenerator.DefineLabel();
            //implGenerator.Emit(OpCodes.Br, stepOverLabel);

            implGenerator.MarkLabel(function.StateMachine.SuspendLabel.Label!.Value);

            //var savePrmsEmitNode = new SaveVariablesEmitNode(function.StateMachine, scope);
            //savePrmsEmitNode.Prepare(functionScope.Module!, emitNodes, implGenerator);
            //savePrmsEmitNode.Emit(implGenerator);

            //implGenerator.MarkLabel(stepOverLabel);

            implGenerator.Emit(OpCodes.Ret);

            _ = externScopeType.CreateType();
            generator.Emit(OpCodes.Ret);
        }
        else
        {
            foreach (var node in emitNodes)
                node.Prepare(functionScope.Module!, emitNodes, generator);

            foreach (var node in emitNodes)
                node.Emit(generator);

            if (emitNodes.Length == 0 || emitNodes[^1] is not SingleOpcodeEmitNode { OpCode.Value: 0x2a }) // ret
                generator.Emit(OpCodes.Ret);
        }
    }

    public void InitFunctionContext(Parser.TreeNode functionAst, Scope scope)
    {
        var functionName = functionAst["FunctionName"]!.Value;
        var resultAst = functionAst["Signature\\Result"];
        var parametersNode = functionAst["Signature\\Parameters"]!;
        var parameters = parametersNode.Value is "()" ? [] : Utils.EnumerateParametersList(parametersNode, scope).ToArray();

        var parametersTypes = parameters!
            .Select(p =>
            {
                var type = p.Type ?? throw new InvalidOperationException("Unknown param type");
                if (p.IsRestParamter)
                    return type.MakeArrayType();

                return type;
            })
            .ToArray();

        var resultInfo = resultAst is null
            ? []
            : resultAst["[Parameters]"] is { } resultPrms
                ? Utils.EnumerateParametersList(resultPrms, scope).ToArray()
                : [new ParameterListItem(
                        "",
                        (TypeInfo?)scope.ResolveEntity(resultAst!["Type"]!) ?? throw new InvalidOperationException("Unknown result type"),
                        false)];

        var resultType = resultInfo switch
        {
            { Length: 0 } => typeof(void),
            { Length: 1 } => resultInfo[0].Type,
            _ => Utils.MakeTupleType(resultInfo)
        };

        if (resultAst?.FragmentName == "ParameterList")
        {
            var returnParametersInfo = Utils.EnumerateParametersList(resultAst, scope).ToArray();
        }

        scope.Package!.Functions.Add(functionName, new FunctionContext(functionName, scope.File, null)
        {
            Ast = functionAst,
            ParametersTypes = parametersTypes,
            ReturnType = resultType,
            ContainsRestParamter = parameters[^1].IsRestParamter
        });
    }

    public void DefineClrFunction(FunctionContext functionContext, Scope scope)
    {
        var functionName = functionContext.Ast!["FunctionName"]!.Value;
        var parametersNode = functionContext.Ast["Signature\\Parameters"]!;
        var parameters = parametersNode.Value is "()" ? [] : Utils.EnumerateParametersList(parametersNode, scope).ToArray();

        var methodInfo = scope.Package!.ClrTypeBuilder!.DefineMethod(
            functionName,
            _methodAttributes,
            functionContext.ReturnType,
            functionContext.ParametersTypes);

        for (int i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            var prm = methodInfo.DefineParameter(i + 1, ParameterAttributes.None, parameter.Name);
            if (parameter.IsRestParamter)
                prm.SetCustomAttribute(new CustomAttributeBuilder(typeof(ParamArrayAttribute).GetConstructor(Type.EmptyTypes)!, []));
        }

        functionContext.ClrMethodInfo = methodInfo;
    }
}
