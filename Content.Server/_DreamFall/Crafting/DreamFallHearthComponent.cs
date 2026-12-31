using Robust.Shared.Prototypes;

namespace Content.Server._DreamFall.Crafting;

[RegisterComponent]
public sealed partial class DreamFallHearthComponent : Component
{
    [DataField] public int Fuel = 3;
    public EntProtoId? Meal;
    public float Remaining;
}
