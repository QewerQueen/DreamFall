using Content.Shared.Damage;
using Robust.Shared.GameStates;

namespace Content.Shared.Weapons.Melee;

[ByRefEvent]
public readonly record struct DreamFallStrikeEvent(EntityUid Attacker, EntityUid Defender, DamageSpecifier Actual);

/// <summary>Allows the active weapon to deflect a precise melee attack.</summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DreamFallParryComponent : Component
{
    [DataField] public float StaminaCost = 18f;
    [DataField] public TimeSpan Recovery = TimeSpan.FromSeconds(0.8);
}
