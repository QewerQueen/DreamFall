namespace Content.Server._DreamFall.Combat;

public enum StrikeZone : byte
{
    Torso,
    Head,
    Arms,
    Legs,
}

[RegisterComponent]
public sealed partial class DreamFallFighterComponent : Component
{
    public StrikeZone Aim;
    public int Practice;
    public int Skill => Math.Min(5, Practice / 5);

    [DataField] public int Strength = 10;
    [DataField] public int Endurance = 10;

    // Local injuries track actual physical damage after mitigation, not another health pool.
    public readonly float[] Cuts = new float[4];
    public float LegImpact;
    public bool Fracture => LegImpact >= 20;
    public float LegPenalty => Fracture ? 0.45f : Math.Min(0.3f, (Cuts[(int)StrikeZone.Legs] + LegImpact) / 100);
    public float ArmPenalty => Math.Min(0.35f, Cuts[(int)StrikeZone.Arms] / 100);
}
