using Robust.Shared.Serialization;

namespace Content.Shared._DreamFall.Combat;

[Serializable, NetSerializable]
public sealed class DreamFallSheetEvent(NetEntity actor, int strength, int endurance, int practice,
    int skill, float[] cuts, float impact, bool fracture, string blood, string[] injuries, string[] training) : EntityEventArgs
{
    public readonly string[] Training = training;
    public readonly string Blood = blood;
    public readonly string[] Injuries = injuries;
    public readonly NetEntity Actor = actor;
    public readonly int Strength = strength;
    public readonly int Endurance = endurance;
    public readonly int Practice = practice;
    public readonly int Skill = skill;
    public readonly float[] Cuts = cuts;
    public readonly float Impact = impact;
    public readonly bool Fracture = fracture;
}
