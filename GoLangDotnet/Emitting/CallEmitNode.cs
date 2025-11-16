using System.Reflection;
using System.Reflection.Emit;
using System.Security.Claims;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace GoLangDotnet.Emitting;

internal record CallEmitNode : IEmitNode
{
    public CallEmitNode(MethodBase callingMethod)
    {
        ClrMethodInfo = callingMethod ?? throw new ArgumentNullException(nameof(callingMethod));
    }

    public CallEmitNode(FunctionContext function)
    {
        Function = function ?? throw new ArgumentNullException(nameof(function));
    }

    public MethodBase? ClrMethodInfo { get; }
    public FunctionContext? Function { get; }

    public Type ResultType => ClrMethodInfo is not null 
        ? ClrMethodInfo switch
        {
            MethodInfo mi => mi.ReturnType,
            ConstructorInfo ci => ci.DeclaringType!,
            null => throw new ArgumentNullException(),
            _ => typeof(void)
        }
        : Function!.ReturnType;

    public void Emit(ILGenerator generator)
    {
        EmitHelpers.EmitCall(generator, ClrMethodInfo ?? Function!.ClrMethodInfo!);
    }

    public void Prepare(ModuleBuilder module, Scope scope)
    {
        if (ClrMethodInfo is null && Function?.ClrMethodInfo is null)
            throw new InvalidOperationException("Method is not set");
    }
}
