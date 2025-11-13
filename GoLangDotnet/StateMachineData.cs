using System.Reflection.Emit;
using GoLangDotnet.Emitting;

namespace GoLangDotnet;

internal sealed class StateMachineData(FunctionContext function)
{
    public readonly Variable ContinueAction = new("<>continueAction",typeof(Action), function);
    public readonly Variable StateIndex = new("<>stateIndex", typeof(int), function);
    public readonly Variable State = new("<>state", typeof(object), function);
    public readonly List<Variable> TempVariables = [];
    public readonly List<StateLabelEmitNode> ResumeLabels = [];
    public TypeBuilder? StateTypeBuilder;
    public StateLabelEmitNode SuspendLabel = new();
}
