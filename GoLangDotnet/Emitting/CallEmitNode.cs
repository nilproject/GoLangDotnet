using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

public record CallEmitNode(MethodBase CallingMethod) : IEmitNode
{
    public Type ResultType => CallingMethod switch
    {
        MethodInfo mi => mi.ReturnType,
        ConstructorInfo ci => ci.DeclaringType!,
        _ => typeof(void)
    };

    public void Emit(MethodBuilder methodBuilder, ILGenerator generator)
    {
        EmitHelpers.EmitCall(generator, CallingMethod);
    }

    public void Prepare(IList<IEmitNode> methodBody, MethodBuilder methodBuilder, ILGenerator generator)
    {
    }
}
