using System.Reflection.Emit;
using GoLangDotnet.Emitting;

namespace GoLangDotnet;

internal sealed class StateMachineData()
{
    public readonly Field ContinueAction = new("<>continueAction",typeof(Action));
    public readonly Field StateIndex = new("<>stateIndex", typeof(int));
    public readonly Field State = new("<>state", typeof(object));
    public readonly List<StateLabelEmitNode> ResumeLabels = [];
    public readonly LabelEmitNode ReturnLabel = new();
    public readonly StateLabelEmitNode SuspendLabel = new();
    public required Field ResultField;
}
