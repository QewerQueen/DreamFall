using System.Linq;
using Content.Shared._DreamFall.Combat;
namespace Content.Server._DreamFall.Combat;

[RegisterComponent]
public sealed partial class DreamFallFighterComponent : Component
{
    public StrikeZone Aim;
    public int Practice;
    public int Perception = 10;
    public int Intelligence = 10;
    public int Constitution = 10;
    public int Speed = 10;
    public int Fortune = 10;
    public Dictionary<string, int> Skills = new();

    public float WorkTime(string skill) =>
        Math.Clamp(1f - (Intelligence - 10) * 0.025f - Skills.GetValueOrDefault(skill) * 0.006f, 0.45f, 1.4f);

    public float Accuracy(string skill) =>
        Math.Clamp(1f + (Perception - 10) * 0.03f + Skills.GetValueOrDefault(skill) * 0.006f, 0.8f, 1.6f);

    public string[] TrainingReport()
    {
        var rows = new List<string>
        {
            Loc.GetString("df-stats-mind", ("per", Perception), ("int", Intelligence)),
            Loc.GetString("df-stats-body", ("con", Constitution), ("spd", Speed), ("luck", Fortune)),
        };
        foreach (var (key, value) in Skills.OrderByDescending(pair => pair.Value))
            rows.Add($"{Loc.GetString("df-skill-" + key)}  {value}");
        return rows.ToArray();
    }

    public TimeSpan NextMove;
    public int Skill => Math.Min(5, Practice / 5);

    [DataField] public int Strength = 10;
    [DataField] public int Endurance = 10;

    // Local injuries track actual physical damage after mitigation, not another health pool.
    public readonly float[] Cuts = new float[Enum.GetValues<StrikeZone>().Length];
    public readonly float[] Punctures = new float[Enum.GetValues<StrikeZone>().Length];
    public readonly byte[] Surgery = new byte[Enum.GetValues<StrikeZone>().Length];
    public readonly bool[] Missing = new bool[Enum.GetValues<StrikeZone>().Length];

    public float Wounds(StrikeZone zone) => Cuts[(int)zone] + Punctures[(int)zone];
    public float LegWounds => Wounds(StrikeZone.Legs) + Wounds(StrikeZone.LeftLeg) + Wounds(StrikeZone.RightLeg);
    public float ArmWounds => Wounds(StrikeZone.Arms) + Wounds(StrikeZone.LeftArm) + Wounds(StrikeZone.RightArm);
    public float LegImpact;
    public bool Fracture => LegImpact >= 20;
    public float LegPenalty => Missing[(int)StrikeZone.LeftLeg] && Missing[(int)StrikeZone.RightLeg] ? 0.88f :
        Missing[(int)StrikeZone.LeftLeg] || Missing[(int)StrikeZone.RightLeg] ? 0.65f :
        Fracture ? 0.45f : Math.Min(0.3f, (LegWounds + LegImpact) / 100);
    public float ArmPenalty => Math.Min(0.35f, ArmWounds / 100);
}
