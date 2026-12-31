using Content.Shared.Actions;

namespace Content.Shared._DreamFall;

public sealed partial class DreamFallSurveyEvent : InstantActionEvent
{
    [DataField(required: true)] public string Mode = "";
}
