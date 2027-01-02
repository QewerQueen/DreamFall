using System.Linq;
using Content.Shared._DreamFall.Combat;
using Content.Shared.Administration;
using Content.Shared.Body.Components;
using Robust.Shared.Console;
using Robust.Shared.Player;

namespace Content.Server._DreamFall.Combat;

[AnyCommand]
public sealed partial class DreamFallSheetCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entities = default!;
    public string Command => "dfsheet";
    public string Description => Loc.GetString("df-hud-skills");
    public string Help => Command;

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player is { AttachedEntity: { } uid } session && _entities.HasComponent<BloodstreamComponent>(uid))
            _entities.System<DreamFallCombatSystem>().SendSheet(uid, session);
    }
}

public sealed partial class DreamFallCombatSystem
{
    public void SendSheet(EntityUid uid, ICommonSession session)
    {
        if (session.AttachedEntity != uid)
            return;
        var fighter = EnsureComp<DreamFallFighterComponent>(uid);
        RaiseNetworkEvent(new DreamFallSheetEvent(GetNetEntity(uid), fighter.Strength, fighter.Endurance,
            fighter.Practice, fighter.Skill, Enum.GetValues<Content.Shared._DreamFall.Combat.StrikeZone>().Select(fighter.Wounds).ToArray(), fighter.LegImpact, fighter.Fracture,
            BloodReport(uid), InjuryReport(fighter), fighter.TrainingReport()), session);
    }
}
