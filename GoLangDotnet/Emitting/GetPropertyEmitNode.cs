using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal record GetPropertyEmitNode(PropertyInfo PropertyInfo) : IEmitNode
{
    public Type ResultType => PropertyInfo.PropertyType;

    public void Emit(ILGenerator generator)
    {
        EmitHelpers.EmitCall(generator, PropertyInfo.GetMethod!);
    }

    public void Prepare(ModuleBuilder module, Scope scope)
    {
    }
}
