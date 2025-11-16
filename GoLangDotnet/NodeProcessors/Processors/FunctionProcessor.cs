using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class FunctionProcessor(ProcessorsRepository processors)
{
    private const MethodAttributes _methodAttributes = MethodAttributes.Static | MethodAttributes.Public | MethodAttributes.HideBySig;
    private const FieldAttributes _stateMachineFieldAttributes = FieldAttributes.RTSpecialName | FieldAttributes.Public;

    /*public bool Prepare(FunctionContext function, Scope scope)
    {
        var functionScope = scope.GetChild(function);
        return processors.Prepare(function.Ast!["Body"]!, functionScope);
    }*/

    public void BuildEmitNodes(FunctionContext function, Scope scope)
    {
        var functionScope = scope.GetChild(function);

        foreach (var prm in function.Parameters)
            functionScope.Entities!.Add(prm.Name!, new(prm.Name!, prm.Type, functionScope) { });

        foreach (var parameter in function.Returns)
        {
            if (parameter.Name is not null)
            {
                functionScope.Entities!.Add(
                    parameter.Name,
                    new(parameter.Name, parameter.Type, functionScope));
            }
        }

        var emitNodes = processors.BuildEmitNodes(function.Ast!["Body"]!, functionScope).ToArray();

        function.EmitNodes = emitNodes;
    }

    public void Emit(FunctionContext function, Scope scope)
    {
        if (function.ClrMethodInfo is null)
            throw new InvalidOperationException();

        var functionScope = scope.GetChild(function);
        var emitNodes = function.EmitNodes ?? throw new InvalidOperationException();
        var methodBuilder = (function.ClrMethodInfo as MethodBuilder)!;
        var generator = methodBuilder.GetILGenerator();

        for (int i = 0; i < emitNodes.Length; i++)
            emitNodes[i].Prepare(functionScope.Module!, functionScope);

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

        if (function.StateMachine != null)
        {
            var externScopeType = function.ExternScope;
            function.StateMachine.ContinueAction.ClrFieldInfo = externScopeType!.DefineField(function.StateMachine.ContinueAction.Name, function.StateMachine.ContinueAction.Type, _stateMachineFieldAttributes);
            function.StateMachine.StateIndex.ClrFieldInfo = externScopeType.DefineField(function.StateMachine.StateIndex.Name, function.StateMachine.StateIndex.Type, _stateMachineFieldAttributes);

            foreach (var tempVar in function.StateMachine.TasksVars)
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

            function.StateMachine.SuspendLabel.Prepare(functionScope.Module!, scope);

            foreach (var ent in functionScope.Entities)
            {
                ent.Value.ClrParameterInfo = null;
                ent.Value.ClrLocalVariableInfo = implGenerator.DeclareLocal(ent.Value.Type);
                ent.Value.ClrFieldInfo = externScopeType.DefineField("<var>" + ent.Key, ent.Value.Type, _stateMachineFieldAttributes);
            }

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

            if (function.StateMachine.ResumeLabels.Count > 1)
                throw new InvalidOperationException();

            int resumeLabelsIdCounter = 0;
            updateLabelsIdsRange(function.StateMachine.ResumeLabels[0], ref resumeLabelsIdCounter);

            //var initRunLabel = implGenerator.DefineLabel();
            implGenerator.Emit(OpCodes.Ldc_I4_M1);
            implGenerator.Emit(OpCodes.Ceq);
            implGenerator.Emit(OpCodes.Brfalse, function.StateMachine.ResumeLabels[0]);

            /*int resumeLabelsIdCounter = 0;
            foreach (var label in function.StateMachine.ResumeLabels)
            {
                var endId = updateLabelsIdsRange(label, ref resumeLabelsIdCounter);
                EmitHelpers.EmitLoadPrm(implGenerator, statePrm);
                EmitHelpers.EmitLoadField(implGenerator, function.StateMachine.StateIndex.ClrFieldInfo);
                implGenerator.Emit(OpCodes.Ldc_I4, endId);
                implGenerator.Emit(OpCodes.Clt);
                implGenerator.Emit(OpCodes.Brtrue, label);
            }*/

            //implGenerator.MarkLabel(initRunLabel);

            for (int i = 0; i < emitNodes.Length; i++)
                emitNodes[i].Emit(implGenerator);

            implGenerator.MarkLabel(function.StateMachine.SuspendLabel);

            implGenerator.Emit(OpCodes.Ret);

            _ = externScopeType.CreateType();
            generator.Emit(OpCodes.Ret);
        }
        else
        {
            foreach (var node in emitNodes)
                node.Prepare(functionScope.Module!, scope);

            foreach (var node in emitNodes)
                node.Emit(generator);

            if (emitNodes.Length == 0 || emitNodes[^1] is not SingleOpcodeEmitNode { OpCode.Value: 0x2a }) // ret
                generator.Emit(OpCodes.Ret);
        }
    }

    public FunctionContext InitFunctionContext(Parser.TreeNode functionAst, Scope scope)
    {
        var functionName = functionAst["FunctionName"]!.Value;
        var resultAst = functionAst["Signature\\Result"];
        var parametersNode = functionAst["Signature\\Parameters"]!;
        var parameters = parametersNode.Value is "()" ? [] : Utils.EnumerateParametersList(parametersNode, scope).ToArray();

        var returns = resultAst is null
            ? []
            : resultAst["[Parameters]"] is { } resultPrms
                ? Utils.EnumerateParametersList(resultPrms, scope).ToArray()
                : [new ParameterItem(
                        "",
                        (TypeInfo?)scope.ResolveEntity(resultAst!["Type"]!) ?? throw new InvalidOperationException("Unknown result type"),
                        false)];

        return new FunctionContext(functionName, scope.File, null)
        {
            Ast = functionAst,
            Parameters = parameters,
            Returns = returns,
            ContainsRestParamter = parameters.Length > 0 ? parameters[^1].IsRestParamter : false,
            ReturnType = returns switch
            {
                { Length: 0 } => typeof(void),
                { Length: 1 } => returns[0].Type,
                _ => Utils.MakeTupleType(returns)
            }
        };
    }

    public void DefineClrFunction(FunctionContext function, Scope scope)
    {
        var functionName = function.Ast!["FunctionName"]!.Value;
        var parameters = function.Parameters;

        var methodInfo = scope.Package!.ClrTypeBuilder!.DefineMethod(
            functionName,
            _methodAttributes,
            function.ReturnType,
            [.. function.Parameters.Select(x => x.Type)]);

        for (int i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            var prm = methodInfo.DefineParameter(i + 1, ParameterAttributes.None, parameter.Name);
            if (parameter.IsRestParamter)
                prm.SetCustomAttribute(new CustomAttributeBuilder(typeof(ParamArrayAttribute).GetConstructor(Type.EmptyTypes)!, []));
        }

        function.ClrMethodInfo = methodInfo;
    }
}
