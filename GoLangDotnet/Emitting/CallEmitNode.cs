using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public record CallEmitNode : IEmitNode
{
    public CallEmitNode(MethodBase callingMethod)
    {
        CallingMethod = callingMethod ?? throw new ArgumentNullException(nameof(callingMethod));
    }

    public MethodBase CallingMethod { get; }

    public Type ResultType => CallingMethod switch
    {
        MethodInfo mi => mi.ReturnType,
        ConstructorInfo ci => ci.DeclaringType!,
        null => throw new ArgumentNullException(),
        _ => typeof(void)
    };

    public void Emit(ILGenerator generator)
    {
        EmitHelpers.EmitCall(generator, CallingMethod);
    }

    public void Prepare(ModuleBuilder module, IList<IEmitNode> methodBody, ILGenerator generator)
    {
    }
}
