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
    [Dependency] private readonly Robust.Shared.Audio.Systems.SharedAudioSystem _injuryAudio = default!;
    [Dependency] private MovementSpeedModifierSystem _speed = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;

    public void SelectZone(EntityUid actor, StrikeZone zone)
    {
        EnsureComp<DreamFallFighterComponent>(actor).Aim = zone;
        var stance = EnsureComp<DreamFallStanceComponent>(actor);
        stance.Aim = zone;
        Dirty(actor, stance);
    }

    public override void Initialize()
    {
        base.Initialize();
        InitializeMedicine();
        SubscribeLocalEvent<DreamFallWeaponSkillComponent, GetMeleeDamageEvent>(OnWeaponDamage);
        SubscribeLocalEvent<DreamFallParryComponent, DreamFallStrikeEvent>(OnStrike);
        SubscribeLocalEvent<DreamFallFighterComponent, RefreshMovementSpeedModifiersEvent>(OnMovement);
        SubscribeLocalEvent<DreamFallFighterComponent, DamageModifyEvent>(OnGuard);
        SubscribeLocalEvent<DreamFallFighterComponent, DamageDealtEvent>(OnWounds);
        SubscribeLocalEvent<DreamFallFighterComponent, RejuvenateEvent>(OnRejuvenate);
    }

    private void OnWeaponDamage(Entity<DreamFallWeaponSkillComponent> weapon, ref GetMeleeDamageEvent args)
    {
        if (!TryComp<DreamFallFighterComponent>(args.User, out var fighter))
            return;

        var proficiency = fighter.Skills.Count == 0
            ? fighter.Skill
            : Math.Min(5f, fighter.Skills.GetValueOrDefault(weapon.Comp.Skill) / 10f);
        var multiplier = 1f + (fighter.Strength - 10) * 0.03f + proficiency * 0.04f - fighter.ArmPenalty;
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
        // A non-DreamFall body can acquire its first local wound here.
        if (!HasComp<DreamFallFighterComponent>(defender))
            EnsureComp<DreamFallFighterComponent>(defender).Cuts[(int)source.Aim] = slash.Float();
        var zone = source.Aim;
        // DamageDealtEvent tracks the actual wounds for all weapon types.
        var amount = slash.Float() * Math.Clamp(1f - (Comp<DreamFallFighterComponent>(defender).Endurance - 10) * 0.04f, 0.5f, 1.5f);
        source.Practice = Math.Min(25, source.Practice + 1);
        if (zone is StrikeZone.Legs or StrikeZone.LeftLeg or StrikeZone.RightLeg)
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
        var speed = Math.Clamp(1f + (fighter.Speed - 10) * 0.035f, 0.7f, 1.3f);
        args.ModifySpeed(speed * (1f - fighter.LegPenalty) * pace * (stance?.Guard == "parry" ? 0.8f : 1f));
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
        factor *= Math.Clamp(1f - (fighter.Constitution - 10) * 0.02f, 0.8f, 1.2f);
        foreach (var type in new[] { "Blunt", "Slash", "Piercing" })
            if (args.Damage.DamageDict.TryGetValue(type, out var value) && value > 0)
                args.Damage.DamageDict[type] = value * factor;
    }

    private void OnWounds(Entity<DreamFallFighterComponent> ent, ref DamageDealtEvent args)
    {
        var fighter = ent.Comp;
        var fractured = fighter.Fracture;
        var oldPenalty = fighter.LegPenalty;
        var zone = CompOrNull<DreamFallFighterComponent>(args.Origin)?.Aim ?? StrikeZone.Torso;
        if (args.Damage.DamageDict.TryGetValue("Blunt", out var blunt))
        {
            if (blunt < 0)
                fighter.LegImpact = MathF.Max(0, fighter.LegImpact + blunt.Float());
            else if (args.Origin != null && zone is StrikeZone.LeftLeg or StrikeZone.RightLeg or StrikeZone.Legs)
                fighter.LegImpact += blunt.Float();
        }
        if (args.Damage.DamageDict.TryGetValue("Slash", out var slash))
        {
            RecordWound(fighter.Cuts, zone, slash.Float());
            if (slash >= 12 && fighter.Cuts[(int)zone] >= 50 && IsLimb(zone))
                Sever((ent.Owner, fighter), zone);
        }
        if (args.Damage.DamageDict.TryGetValue("Piercing", out var piercing))
            RecordWound(fighter.Punctures, zone, piercing.Float());
        if (!fractured && fighter.Fracture)
            _injuryAudio.PlayPvs(new Robust.Shared.Audio.SoundCollectionSpecifier("DreamFallBreakBone"), ent.Owner);
        if (oldPenalty != fighter.LegPenalty)
            _speed.RefreshMovementSpeedModifiers(ent.Owner);
    }

    private void OnRejuvenate(EntityUid uid, DreamFallFighterComponent fighter, RejuvenateEvent args)
    {
        Array.Clear(fighter.Cuts);
        Array.Clear(fighter.Punctures);
        Array.Clear(fighter.Surgery);
        fighter.LegImpact = 0;
        _speed.RefreshMovementSpeedModifiers(uid);
    }
}
