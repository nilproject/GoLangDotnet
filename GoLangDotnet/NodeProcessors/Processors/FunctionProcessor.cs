using System.Reflection;
using System.Reflection.Emit;
using GoLangDotnet.Emitting;
using NiL.PG;

namespace GoLangDotnet.NodeProcessors.Processors;

internal class FunctionProcessor(ProcessorsRepository processors)
{
    private const MethodAttributes _methodAttributes = MethodAttributes.Static | MethodAttributes.Public | MethodAttributes.HideBySig;
    private const FieldAttributes _stateMachineFieldAttributes = FieldAttributes.RTSpecialName | FieldAttributes.Public;

    public void BuildEmitNodes(FunctionContext function, Scope scope)
    {
        var functionScope = scope.GetChild(function);

        foreach (var prm in function.Parameters)
        {
            if (prm.Name is not null)
            {
                functionScope.Entities!.Add(prm.Name, new(prm.Name, prm.Type, functionScope) { });
            }
        }

        foreach (var parameter in function.Returns)
        {
            if (parameter.Name is not null)
            {
                functionScope.Entities!.Add(parameter.Name, new(parameter.Name, parameter.Type, functionScope));
            }
        }

        var emitNodes = processors.BuildEmitNodes(function.Ast!["Body"]!, functionScope).ToArray();

        function.EmitNodes = emitNodes;
    }

    public void Emit(FunctionContext function, Scope functionScope)
    {
        if (function.ClrMethodInfo is null)
            throw new InvalidOperationException();

        var emitNodes = function.EmitNodes ?? throw new InvalidOperationException();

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

            function.ClosureTypeBuilder = externScopeType;
        }

        if (function.StateMachine != null)
        {
            var closureType = function.ClosureTypeBuilder;
            function.StateMachine.ContinueAction.ClrFieldInfo = closureType!.DefineField(function.StateMachine.ContinueAction.Name, function.StateMachine.ContinueAction.Type, _stateMachineFieldAttributes);
            function.StateMachine.StateIndex.ClrFieldInfo = closureType.DefineField(function.StateMachine.StateIndex.Name, function.StateMachine.StateIndex.Type, _stateMachineFieldAttributes);

            if (function.ReturnType != typeof(ValueTask)
                && (!function.ReturnType.IsConstructedGenericType
                    || function.ReturnType.GetGenericTypeDefinition() != typeof(ValueTask<>)))
            {
                throw new InvalidOperationException();
            }

            var taskCompletionSourceField = closureType.DefineField(
                nameof(TaskCompletionSource),
                function.ReturnType == typeof(ValueTask)
                ? typeof(TaskCompletionSource)
                : typeof(TaskCompletionSource<>).MakeGenericType(function.ReturnType.GetGenericArguments()),
                _stateMachineFieldAttributes);

            if (function.ReturnType != typeof(ValueTask))
            {
                var resultFieldInfo = closureType.DefineField("<>result", function.ReturnType.GetGenericArguments()[0], _stateMachineFieldAttributes);
                function.StateMachine.ResultField.ClrFieldInfo = resultFieldInfo;
            }

            var implMethod = closureType.DefineMethod("Invoke", MethodAttributes.Public | MethodAttributes.HideBySig);

            {
                var ctor = closureType.DefineConstructor(MethodAttributes.Public, CallingConventions.Standard, null);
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

            implMethod.SetParameters(closureType);
            implMethod.DefineParameter(1, ParameterAttributes.None, "state");
            var statePrm = implMethod.GetParameters().Single();
            implMethod.SetParameters();
            function.ClosureVariable!.ClrParameterInfo = statePrm;

            var implGenerator = implMethod.GetILGenerator();

            function.StateMachine.SuspendLabel.Prepare(functionScope.Module!, functionScope);

            foreach (var ent in functionScope.Entities)
            {
                ent.Value.ClrParameterInfo = null;
                ent.Value.ClrLocalVariableInfo = implGenerator.DeclareLocal(ent.Value.Type);

                if (ent.Key.StartsWith("<temp>"))
                    continue;

                ent.Value.ClrFieldInfo = closureType.DefineField("<var>" + ent.Key, ent.Value.Type, _stateMachineFieldAttributes);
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

            implGenerator.Emit(OpCodes.Ldc_I4_M1);
            implGenerator.Emit(OpCodes.Ceq);
            implGenerator.Emit(OpCodes.Brfalse, function.StateMachine.ResumeLabels[0]);

            for (int i = 0; i < emitNodes.Length; i++)
                emitNodes[i].Emit(implGenerator);

            implGenerator.MarkLabel(function.StateMachine.SuspendLabel);

            implGenerator.Emit(OpCodes.Ldarg_0);
            implGenerator.Emit(OpCodes.Ldfld, taskCompletionSourceField);
            implGenerator.Emit(OpCodes.Ldnull);
            var initTcsLabel = implGenerator.DefineLabel();
            implGenerator.Emit(OpCodes.Beq_S, initTcsLabel);
            implGenerator.Emit(OpCodes.Ret);

            implGenerator.MarkLabel(initTcsLabel);

            implGenerator.Emit(OpCodes.Ldarg_0);
            implGenerator.Emit(OpCodes.Newobj, taskCompletionSourceField.FieldType.GetConstructor(Type.EmptyTypes)!);
            implGenerator.Emit(OpCodes.Stfld, taskCompletionSourceField);

            implGenerator.MarkLabel(function.StateMachine.ReturnLabel);
            implGenerator.Emit(OpCodes.Ret);

            _ = closureType.CreateType();

            var generator = (function.ClrMethodInfo as MethodBuilder)!.GetILGenerator();
            var externScopeVar = generator.DeclareLocal(closureType);

            generator.Emit(OpCodes.Newobj, closureType.GetConstructor(Type.EmptyTypes)!);
            generator.Emit(OpCodes.Stloc_0);

            for (var i = 0; i < function.Parameters.Length; i++)
            {
                if (function.Parameters[i].Name is null)
                    continue;

                generator.Emit(OpCodes.Ldloc_0);

                switch (i)
                {
                    case 0: generator.Emit(OpCodes.Ldarg_0); break;
                    case 1: generator.Emit(OpCodes.Ldarg_1); break;
                    case 2: generator.Emit(OpCodes.Ldarg_2); break;
                    case 3: generator.Emit(OpCodes.Ldarg_3); break;
                    default: generator.Emit(i < 256 ? OpCodes.Ldarg_S : OpCodes.Ldarg, i); break;
                }

                generator.Emit(OpCodes.Stfld, functionScope.Entities[function.Parameters[i].Name!].ClrFieldInfo!);
            }

            generator.Emit(OpCodes.Ldloc_0);
            generator.EmitCall(implMethod);

            generator.Emit(OpCodes.Ldloc_0);
            generator.Emit(OpCodes.Ldfld, taskCompletionSourceField);
            generator.Emit(OpCodes.Ldnull);
            var immediateReturnLabel = generator.DefineLabel();
            generator.Emit(OpCodes.Beq_S, immediateReturnLabel);

            if (function.StateMachine.ResultField is not null)
            {
                generator.Emit(OpCodes.Ldloc_0);
                generator.Emit(OpCodes.Ldfld, taskCompletionSourceField);
                var taskProp = taskCompletionSourceField.FieldType.GetProperty(nameof(TaskCompletionSource<>.Task))!;
                generator.EmitCall(taskProp.GetMethod!);
                generator.EmitCall(function.ReturnType.GetConstructor([taskProp.PropertyType])!);
                generator.Emit(OpCodes.Ret);
            }

            generator.MarkLabel(immediateReturnLabel);

            if (function.StateMachine.ResultField is not null)
            {
                generator.Emit(OpCodes.Ldloc_0);
                generator.Emit(OpCodes.Ldfld, function.StateMachine.ResultField!.ClrFieldInfo!);
                generator.EmitCall(function.ReturnType.GetConstructor([function.StateMachine.ResultField.ClrFieldInfo!.FieldType])!);
            }

            generator.Emit(OpCodes.Ret);
        }
        else
        {
            var generator = (function.ClrMethodInfo as MethodBuilder)!.GetILGenerator();
            foreach (var ent in functionScope.Entities)
            {
                ent.Value.ClrParameterInfo = null;
                ent.Value.ClrLocalVariableInfo = generator.DeclareLocal(ent.Value.Type);
            }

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
            ContainsRestParamter = parameters.Length > 0 ? parameters[^1].IsRestParameter : false,
            ReturnType = returns switch
            {
                { Length: 0 } => typeof(void),
                { Length: 1 } => returns[0].Type,
                _ => Utils.MakeTupleType(returns)
            }
        };
    }

    public void DefineClrFunction(FunctionContext function, PackageContext package)
    {
        var functionName = function.Ast!["FunctionName"]!.Value;
        var parameters = function.Parameters;

        var methodInfo = package!.ClrTypeBuilder!.DefineMethod(
            functionName,
            _methodAttributes,
            function.ReturnType,
            [.. function.Parameters.Select(x => x.Type)]);

        for (int i = 0; i < parameters.Length; i++)
        {
            var parameter = parameters[i];
            var prm = methodInfo.DefineParameter(i + 1, ParameterAttributes.None, parameter.Name);
            if (parameter.IsRestParameter)
                prm.SetCustomAttribute(new CustomAttributeBuilder(typeof(ParamArrayAttribute).GetConstructor(Type.EmptyTypes)!, []));
        }

        function.ClrMethodInfo = methodInfo;
    }
}
