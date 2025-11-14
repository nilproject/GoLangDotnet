using System.Reflection.Emit;
using GoLangDotnet.Emitting;

namespace GoLangDotnet;

internal sealed class StateMachineData(Scope scope)
{
    public readonly Variable ContinueAction = new("<>continueAction",typeof(Action), scope);
    public readonly Variable StateIndex = new("<>stateIndex", typeof(int), scope);
    public readonly Variable State = new("<>state", typeof(object), scope);
    public readonly List<Variable> TempVariables = [];
    public readonly List<StateLabelEmitNode> ResumeLabels = [];
    public TypeBuilder? StateTypeBuilder;
    public StateLabelEmitNode SuspendLabel = new();
}
