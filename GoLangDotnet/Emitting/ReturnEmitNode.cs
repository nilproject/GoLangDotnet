using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record ReturnEmitNode(Scope Scope) : IEmitNode
{
    public Type ResultType => typeof(void);

    public void Emit(ILGenerator generator)
    {
        if (Scope.Function!.StateMachine != null)
        {
            generator.Emit(OpCodes.Br, Scope.Function.StateMachine.ReturnLabel);
        }
        else
        {
            generator.Emit(OpCodes.Ret);
        }
    }

    public void Prepare(ModuleBuilder module, Scope functionScope)
    {
    }
}
