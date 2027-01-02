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
    LeftArm,
    RightArm,
    LeftLeg,
    RightLeg,
}

[Serializable, NetSerializable]
public enum DreamFallProcedure : byte
{
    Incise,
    Clamp,
    Retract,
    Reduce,
    Amputate,
    Suture,
    Cauterize,
}

[Serializable, NetSerializable]
public sealed partial class DreamFallOperationEvent : Content.Shared.DoAfter.DoAfterEvent
{
    [DataField] public StrikeZone Zone;
    public override Content.Shared.DoAfter.DoAfterEvent Clone() => new DreamFallOperationEvent { Zone = Zone };
}
