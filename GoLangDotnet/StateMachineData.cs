using System.Reflection.Emit;
using GoLangDotnet.Emitting;

namespace GoLangDotnet;

internal sealed class StateMachineData()
{
    public readonly Field ContinueAction = new("<>continueAction",typeof(Action));
    public readonly Field StateIndex = new("<>stateIndex", typeof(int));
    public readonly Field State = new("<>state", typeof(object));
    public readonly List<Field> TempVariables = [];
    public readonly List<StateLabelEmitNode> ResumeLabels = [];
    public StateLabelEmitNode SuspendLabel = new();
}
