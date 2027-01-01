using Content.Shared._DreamFall.Combat;
using Content.Shared.Administration;
using Content.Shared.Body.Components;
using Robust.Shared.Console;

namespace Content.Server._DreamFall.Combat;

[AnyCommand]
public sealed partial class DreamFallCombatCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entities = default!;
    public string Command => "dfcombat";
    public string Description => Loc.GetString("dreamfall-combat-command");
    public string Help => "dfcombat [head|torso|arms|legs]";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player?.AttachedEntity is not { } uid || !_entities.HasComponent<BloodstreamComponent>(uid))
        {
            shell.WriteError(Loc.GetString("dreamfall-combat-body"));
            return;
        }

        var fighter = _entities.EnsureComponent<DreamFallFighterComponent>(uid);
        if (args.Length > 0)
        {
            if (args.Length != 1 || !Enum.TryParse<StrikeZone>(args[0], true, out var zone) ||
                !Enum.IsDefined(zone))
            {
                shell.WriteError(Help);
                return;
            }
            fighter.Aim = zone;
            _entities.System<SharedAppearanceSystem>().SetData(uid, DreamFallCombatVisual.Aim, zone);
        }
        shell.WriteLine(Loc.GetString("dreamfall-combat-report",
            ("zone", DreamFallVerbSystem.ZoneName(fighter.Aim)), ("skill", fighter.Skill),
            ("strength", fighter.Strength), ("endurance", fighter.Endurance),
            ("head", fighter.Cuts[(int)StrikeZone.Head]), ("torso", fighter.Cuts[(int)StrikeZone.Torso]),
            ("arms", fighter.Cuts[(int)StrikeZone.Arms]), ("legs", fighter.Cuts[(int)StrikeZone.Legs]),
            ("impact", fighter.LegImpact)));
        if (fighter.Fracture)
            shell.WriteLine(Loc.GetString("dreamfall-combat-fracture"));
    }
}
