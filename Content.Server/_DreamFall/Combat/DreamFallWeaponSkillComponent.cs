namespace Content.Server._DreamFall.Combat;

[RegisterComponent]
public sealed partial class DreamFallWeaponSkillComponent : Component
{
    [DataField(required: true)] public string Skill = string.Empty;
}
