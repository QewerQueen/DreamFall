using Robust.Shared.GameStates;

namespace Content.Shared._DreamFall.Combat;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DreamFallStanceComponent : Component
{
    [DataField, AutoNetworkedField] public string Pace = "walk";
    [DataField, AutoNetworkedField] public string Guard = "";
    [DataField, AutoNetworkedField] public bool Feint;
}
