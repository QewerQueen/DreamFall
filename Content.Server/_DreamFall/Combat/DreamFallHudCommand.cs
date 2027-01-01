using Content.Server.Hands.Systems;
using Content.Shared.ActionBlocker;
using Content.Shared.Administration;
using Content.Shared.Body.Components;
using Content.Shared.CombatMode;
using Content.Shared.Ghost.Components;
using Content.Shared.Interaction;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee;
using Robust.Shared.Console;
using Robust.Shared.Timing;

namespace Content.Server._DreamFall.Combat;

[AnyCommand]
public sealed partial class DreamFallHudCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entities = default!;
    [Dependency] private IGameTiming _time = default!;
    public string Command => "dfhud";
    public string Description => Loc.GetString("df-hud-actions");
    public string Help => "dfhud <action> [target]";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length is < 1 or > 2 || shell.Player?.AttachedEntity is not { } user ||
            !_entities.HasComponent<BloodstreamComponent>(user) ||
            _entities.HasComponent<GhostComponent>(user) ||
            !_entities.System<ActionBlockerSystem>().CanConsciouslyPerformAction(user))
            return;

        var state = _entities.EnsureComponent<DreamFallFighterComponent>(user);
        var stance = _entities.EnsureComponent<Content.Shared._DreamFall.Combat.DreamFallStanceComponent>(user);
        var hands = _entities.System<HandsSystem>();
        var combat = _entities.System<SharedCombatModeSystem>();
        var stuns = _entities.System<SharedStunSystem>();
        var pull = _entities.System<PullingSystem>();
        var mode = args[0];
        switch (mode)
        {
            case "up":
                stuns.TryStanding(user);
                return;
            case "down":
                if (!_entities.HasComponent<KnockedDownComponent>(user) && _entities.TryGetComponent<CrawlerComponent>(user, out var crawler))
                    stuns.TryKnockdown(user, crawler.DefaultKnockedDuration, autoStand: false, drop: false);
                return;
            case "swap":
                hands.SwapHands(user, checkActionBlocker: true);
                return;
            case "drop":
                hands.TryDrop(user);
                return;
            case "resist":
                if (_entities.TryGetComponent<PullableComponent>(user, out var pulled))
                    pull.TryStopPull(user, pulled, user);
                return;
            case "combat":
            case "touch":
            case "catch":
                combat.SetInCombatMode(user, mode == "catch" || mode == "combat" && !combat.IsInCombatMode(user));
                return;
            case "feint":
                stance.Feint = !stance.Feint;
                _entities.Dirty(user, stance);
                return;
            case "run":
            case "sneak":
            case "parry":
            case "dodge":
                if (mode is "run" or "sneak")
                    stance.Pace = stance.Pace == mode ? "walk" : mode;
                else
                    stance.Guard = stance.Guard == mode ? "" : mode;
                _entities.Dirty(user, stance);
                _entities.System<MovementSpeedModifierSystem>().RefreshMovementSpeedModifiers(user);
                return;
        }

        if (args.Length != 2 || !NetEntity.TryParse(args[1], out var net) ||
            !_entities.TryGetEntity(net, out var found) || found is not { } target ||
            target == user || !_entities.System<ActionBlockerSystem>().CanInteract(user, target) ||
            !_entities.System<SharedInteractionSystem>().InRangeUnobstructed(user, target, 1.5f) ||
            state.NextMove > _time.CurTime)
            return;

        state.NextMove = _time.CurTime + TimeSpan.FromSeconds(0.4);
        if (mode == "give")
        {
            if (_entities.HasComponent<Content.Shared.Hands.Components.HandsComponent>(target) &&
                hands.TryGetActiveItem(user, out var item) && hands.TryDrop(user, item.Value))
            {
                if (!hands.TryPickupAnyHand(target, item.Value))
                    hands.TryPickupAnyHand(user, item.Value);
            }
            return;
        }
        var melee = _entities.System<SharedMeleeWeaponSystem>();
        if (mode is not ("punch" or "shove" or "kick") ||
            !melee.TryGetWeapon(user, out var weapon, out var component) || weapon != user)
            return;
        combat.SetInCombatMode(user, true);
        if (mode == "shove")
            melee.AttemptDisarmAttack(user, weapon, component, target);
        else if (mode == "kick")
        {
            var previous = state.Aim;
            state.Aim = Content.Shared._DreamFall.Combat.StrikeZone.Legs;
            melee.AttemptLightAttack(user, weapon, component, target);
            state.Aim = previous;
        }
        else
            melee.AttemptLightAttack(user, weapon, component, target);
    }
}
