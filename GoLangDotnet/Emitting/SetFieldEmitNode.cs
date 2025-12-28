using System.Reflection;
using System.Reflection.Emit;

namespace GoLangDotnet.Emitting;

internal class SetFieldEmitNode : IEmitNode
{
    private readonly Field _field;

    public SetFieldEmitNode(Field Field) => _field = Field ?? throw new ArgumentNullException(nameof(Field));

    public Type ResultType => _field.Type;

    public void Emit(ILGenerator generator)
    {
        if (_field.ClrFieldInfo != null)
            generator.Emit(OpCodes.Stfld, _field.ClrFieldInfo);
        else if (_field.ClrPropertyInfo != null)
            EmitHelpers.EmitCall(generator, _field.ClrPropertyInfo.SetMethod!);
        else
            throw new InvalidOperationException();
    }

    public void Prepare(ModuleBuilder module, Scope scope)
    {
    }
}
