using Robust.Shared.Serialization;

namespace Content.Shared._DreamFall.Combat;

[Serializable, NetSerializable]
public enum DreamFallCombatVisual : byte
{
    Aim,
}

[Serializable, NetSerializable]
public enum StrikeZone : byte
{
    Torso,
    Head,
    Arms,
    Legs,
}
