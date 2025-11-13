using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class FunctionProcessor(ScopesManager scopesManager, ProcessorsRepository processors)
{
    private const MethodAttributes _methodAttributes = MethodAttributes.Static | MethodAttributes.Public | MethodAttributes.HideBySig;
    private const FieldAttributes _stateMachineFieldAttributes = FieldAttributes.RTSpecialName | FieldAttributes.Public;

    public void Build(FunctionContext function, ModuleBuilder moduleBuilder)
    {
        using (scopesManager.NewScope(function.File, functionContext: function))
        {
            var methodBuilder = (function.ClrMethodInfo as MethodBuilder)!;
            var generator = methodBuilder.GetILGenerator();

            foreach (var prm in function.ClrMethodInfo!.GetParameters())
                scopesManager.Scope.Entities!.Add(prm.Name!, new(prm.Name!, prm.ParameterType, function) { ClrParameterInfo = prm });

            if (function.ClrMethodInfo.ReturnParameter?.Name != null)
            {
                var prm = function.ClrMethodInfo.ReturnParameter;
                //var local = generator.DeclareLocal(prm.ParameterType);
                scopesManager.Scope.Entities!.Add(prm.Name, new(prm.Name, prm.ParameterType, function)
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
                    var resultParameters = Utils.EnumerateParametersList(result, scopesManager).ToArray();
                    foreach (var parameter in resultParameters)
                    {
                        scopesManager.Scope.Entities!.Add(
                            parameter.Name,
                            new(parameter.Name, parameter.Type, function)
                            {
                                //ClrLocalVariableInfo = generator.DeclareLocal(parameter.Type)
                            });
                    }

                    if (resultParameters.Length > 1)
                    {
                        scopesManager.Scope.Entities!.Add("<temp_ret>", new("<temp_ret>", methodBuilder.ReturnType, function));
                    }
                }
            }

            var emitNodes = processors.Build(function.Ast!["Body"]!, function).ToArray();

            if (function.StateMachine != null)
            {
                var type = (function.ClrMethodInfo.DeclaringType as TypeBuilder)!.DefineNestedType(
#if DEBUG
                    "__" + function.Name,
                    TypeAttributes.RTSpecialName | TypeAttributes.Sealed | TypeAttributes.NestedPublic
#else
                    "<>" + function.Name,
                    TypeAttributes.RTSpecialName | TypeAttributes.Sealed | TypeAttributes.NotPublic
#endif
                    );

                function.StateMachine.StateTypeBuilder = type;
                function.StateMachine.ContinueAction.ClrFieldInfo = type.DefineField(function.StateMachine.ContinueAction.Name, function.StateMachine.ContinueAction.Type, _stateMachineFieldAttributes);
                function.StateMachine.StateIndex.ClrFieldInfo = type.DefineField(function.StateMachine.StateIndex.Name, function.StateMachine.StateIndex.Type, _stateMachineFieldAttributes);

                foreach (var tempVar in function.StateMachine.TempVariables)
                    tempVar.ClrFieldInfo = type.DefineField(tempVar.Name, tempVar.Type, _stateMachineFieldAttributes);

                var implMethod = type.DefineMethod("Invoke", MethodAttributes.Public | MethodAttributes.HideBySig);

                {
                    var ctor = type.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, null);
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

                implMethod.SetParameters(type);
                implMethod.DefineParameter(1, ParameterAttributes.None, "this");
                var statePrm = implMethod.GetParameters().Single();
                implMethod.SetParameters();
                function.StateMachine.State.ClrParameterInfo = statePrm;

                var implGenerator = implMethod.GetILGenerator();

                for (int i = 0; i < emitNodes.Length; i++)
                    emitNodes[i].Prepare(moduleBuilder, emitNodes, implGenerator);

                function.StateMachine.SuspendLabel.Prepare(moduleBuilder, emitNodes, implGenerator);

                foreach (var ent in scopesManager.Scope.Entities)
                {
                    ent.Value.ClrParameterInfo = null;
                    ent.Value.ClrLocalVariableInfo = implGenerator.DeclareLocal(ent.Value.Type);
                }

                var restorePrmsEmitNode = new RestoreVariablesEmitNode(function.StateMachine, scopesManager.Scope);
                restorePrmsEmitNode.Prepare(moduleBuilder, emitNodes, implGenerator);
                restorePrmsEmitNode.Emit(implGenerator);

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

                var stepOverLabel = implGenerator.DefineLabel();
                implGenerator.Emit(OpCodes.Br, stepOverLabel);

                implGenerator.MarkLabel(function.StateMachine.SuspendLabel.Label!.Value);
                var savePrmsEmitNode = new SaveVariablesEmitNode(function.StateMachine, scopesManager.Scope);
                savePrmsEmitNode.Prepare(moduleBuilder, emitNodes, implGenerator);
                savePrmsEmitNode.Emit(implGenerator);

                implGenerator.MarkLabel(stepOverLabel);

                implGenerator.Emit(OpCodes.Ret);

                _ = type.CreateType();
                generator.Emit(OpCodes.Ret);
            }
            else
            {
                foreach (var node in emitNodes)
                    node.Prepare(moduleBuilder, emitNodes, generator);

                foreach (var node in emitNodes)
                    node.Emit(generator);

                if (emitNodes.Length == 0 || emitNodes[^1] is not SingleOpcodeEmitNode { OpCode.Value: 0x2a }) // ret
                    generator.Emit(OpCodes.Ret);
            }
        }
    }

    public void DefineFileFunction(Parser.TreeNode function)
    {
        var file = scopesManager.Scope.FileContext!;
        var functionName = function["FunctionName"]!.Value;
        var result = function["Signature\\Result"];
        var parametersNode = function["Signature\\Parameters"]!;
        var parameters = parametersNode.Value is "()" ? [] : Utils.EnumerateParametersList(parametersNode, scopesManager).ToArray();

        var parametersTypes = parameters!
            .Select(p =>
            {
                var type = p.Type ?? throw new InvalidOperationException("Unknown param type");
                if (p.Rest)
                    return type.MakeArrayType();

                return type;
            })
            .ToArray();

        var resultInfo = result is null
            ? []
            : result["[Parameters]"] is { } resultPrms
                ? Utils.EnumerateParametersList(resultPrms, scopesManager).ToArray()
                : [new ParameterListItem(
                        "",
                        (TypeInfo?)ScopesManager.ResolveEntity(result!["Type"]!, file) ?? throw new InvalidOperationException("Unknown result type"),
                        false)];

        var resultType = resultInfo switch
        {
            { Length: 0 } => typeof(void),
            { Length: 1 } => resultInfo[0].Type,
            _ => Utils.MakeTupleType(resultInfo)
        };

        if (result?.FragmentName == "ParameterList")
        {
            var returnParametersInfo = Utils.EnumerateParametersList(result, scopesManager).ToArray();
        }

        var methodInfo = file.Package.ClrTypeBuilder!.DefineMethod(
            functionName,
            _methodAttributes | (parameters.Length > 0 && parameters[^1].Rest ? (MethodAttributes)(1 << 30) : 0),
            resultType,
            parametersTypes);

        if (result?.FragmentName == "ParameterList")
        {
            if (resultInfo.Length == 1)
            {
                methodInfo.DefineParameter(0, ParameterAttributes.None, result["[ParameterDecl]\\IdentifierList"]!.Value);
            }
            else
            {
                var prm = methodInfo.DefineParameter(0, ParameterAttributes.None, null);
                prm.SetCustomAttribute(new(typeof(TupleElementNamesAttribute).GetConstructor([typeof(string[])])!, [resultInfo.Select(x => x.Name).ToArray()]));
            }
        }

        for (int i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            var prm = methodInfo.DefineParameter(i + 1, ParameterAttributes.None, parameter.Name);
            if (parameter.Rest)
                prm.SetCustomAttribute(new CustomAttributeBuilder(typeof(ParamArrayAttribute).GetConstructor(Type.EmptyTypes)!, []));
        }

        file.AddFunction(methodInfo, functionName, function);
    }
}
