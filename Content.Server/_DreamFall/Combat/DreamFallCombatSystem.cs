using Content.Shared._DreamFall.Combat;
using Content.Shared.Body.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Rejuvenate;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;

namespace Content.Server._DreamFall.Combat;

public sealed partial class DreamFallCombatSystem : EntitySystem
{
    [Dependency] private Content.Shared.StatusEffectNew.StatusEffectsSystem _status = default!;
    [Dependency] private MovementSpeedModifierSystem _speed = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallParryComponent, GetMeleeDamageEvent>(OnBladeDamage);
        SubscribeLocalEvent<DreamFallParryComponent, DreamFallStrikeEvent>(OnStrike);
        SubscribeLocalEvent<DreamFallFighterComponent, RefreshMovementSpeedModifiersEvent>(OnMovement);
        SubscribeLocalEvent<DreamFallFighterComponent, DamageModifyEvent>(OnGuard);
        SubscribeLocalEvent<DreamFallFighterComponent, DamageDealtEvent>(OnHealing);
        SubscribeLocalEvent<DreamFallFighterComponent, RejuvenateEvent>(OnRejuvenate);
    }

    private void OnBladeDamage(Entity<DreamFallParryComponent> blade, ref GetMeleeDamageEvent args)
    {
        if (!TryComp<DreamFallFighterComponent>(args.User, out var fighter))
            return;

        var multiplier = 1f + (fighter.Strength - 10) * 0.03f + fighter.Skill * 0.04f - fighter.ArmPenalty;
        if (_status.HasStatusEffect(args.User, "DreamFallPylonStrengthStatus"))
            multiplier += 0.03f;
        if (fighter.Aim != StrikeZone.Torso && _status.HasStatusEffect(args.User, "DreamFallPylonPerceptionStatus"))
            multiplier += 0.04f;
        args.Damage *= Math.Clamp(multiplier, 0.5f, 1.6f);
    }

    private void OnStrike(Entity<DreamFallParryComponent> blade, ref DreamFallStrikeEvent args)
    {
        var (attacker, defender, actual) = args;
        if (attacker == defender || !HasComp<BloodstreamComponent>(defender) ||
            !actual.DamageDict.TryGetValue("Slash", out var slash) || slash <= 0)
            return;

        var source = EnsureComp<DreamFallFighterComponent>(attacker);
        var target = EnsureComp<DreamFallFighterComponent>(defender);
        var zone = source.Aim;
        target.Cuts[(int)zone] += slash.Float();
        var amount = slash.Float() * Math.Clamp(1f - (target.Endurance - 10) * 0.04f, 0.5f, 1.5f);
        source.Practice = Math.Min(25, source.Practice + 1);
        if (zone == StrikeZone.Legs)
            _speed.RefreshMovementSpeedModifiers(defender);
        else if (zone == StrikeZone.Head)
            _stamina.TakeStaminaDamage(defender, amount * 0.6f, source: attacker);
        else if (zone == StrikeZone.Torso)
            _stamina.TakeStaminaDamage(defender, amount * 0.3f, source: attacker);
        // BloodstreamSystem already applies bleeding from Slash damage.
    }

    public void RecordLanding(EntityUid uid, DamageSpecifier actual)
    {
        if (!HasComp<BloodstreamComponent>(uid) ||
            !actual.DamageDict.TryGetValue("Blunt", out var blunt) || blunt <= 0)
            return;
        var fighter = EnsureComp<DreamFallFighterComponent>(uid);
        fighter.LegImpact += blunt.Float();
        _speed.RefreshMovementSpeedModifiers(uid);
    }

    private void OnMovement(EntityUid uid, DreamFallFighterComponent fighter, RefreshMovementSpeedModifiersEvent args)
    {
        var stance = CompOrNull<DreamFallStanceComponent>(uid);
        var pace = stance?.Pace switch { "sneak" => 0.48f, "run" => 1.12f, _ => 1f };
        args.ModifySpeed((1f - fighter.LegPenalty) * pace * (stance?.Guard == "parry" ? 0.8f : 1f));
    }

    private void OnGuard(EntityUid uid, DreamFallFighterComponent fighter, DamageModifyEvent args)
    {
        if (args.Origin is not { } attacker || attacker == uid ||
            !HasComp<BloodstreamComponent>(attacker) ||
            !EntityManager.System<Content.Shared.ActionBlocker.ActionBlockerSystem>().CanConsciouslyPerformAction(uid) ||
            !EntityManager.System<Content.Shared.Interaction.SharedInteractionSystem>().InRangeUnobstructed(uid, attacker))
            return;
        if (TryComp<DreamFallStanceComponent>(attacker, out var rival) && rival.Feint)
        {
            rival.Feint = false;
            Dirty(attacker, rival);
            return;
        }
        var factor = CompOrNull<DreamFallStanceComponent>(uid)?.Guard switch { "parry" => 0.8f, "dodge" => 0.9f, _ => 1f };
        foreach (var type in new[] { "Blunt", "Slash", "Piercing" })
            if (args.Damage.DamageDict.TryGetValue(type, out var value) && value > 0)
                args.Damage.DamageDict[type] = value * factor;
    }

    private void OnHealing(Entity<DreamFallFighterComponent> ent, ref DamageDealtEvent args)
    {
        if (!args.AnyNegative)
            return;
        var fighter = ent.Comp;
        var oldPenalty = fighter.LegPenalty;
        if (args.Damage.DamageDict.TryGetValue("Blunt", out var blunt) && blunt < 0)
            fighter.LegImpact = MathF.Max(0, fighter.LegImpact + blunt.Float());
        if (args.Damage.DamageDict.TryGetValue("Slash", out var slash) && slash < 0)
        {
            var total = 0f;
            foreach (var wound in fighter.Cuts)
                total += wound;
            if (total > 0)
            {
                var fraction = MathF.Max(0, 1f + slash.Float() / total);
                for (var i = 0; i < fighter.Cuts.Length; i++)
                    fighter.Cuts[i] *= fraction;
            }
        }
        if (oldPenalty != fighter.LegPenalty)
            _speed.RefreshMovementSpeedModifiers(ent.Owner);
    }

    private void OnRejuvenate(EntityUid uid, DreamFallFighterComponent fighter, RejuvenateEvent args)
    {
        Array.Clear(fighter.Cuts);
        fighter.LegImpact = 0;
        _speed.RefreshMovementSpeedModifiers(uid);
    }
}
