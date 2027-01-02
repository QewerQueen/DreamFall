using Content.Shared._DreamFall.Combat;
using Content.Shared.Body;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Standing;
using Content.Shared.Verbs;
using Robust.Shared.Prototypes;

namespace Content.Server._DreamFall.Combat;

[RegisterComponent]
public sealed partial class DreamFallInstrumentComponent : Component
{
    [DataField(required: true)] public DreamFallProcedure Procedure;
}

public sealed partial class DreamFallCombatSystem
{
    [Dependency] private readonly BloodstreamSystem _blood = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedDoAfterSystem _actions = default!;
    [Dependency] private readonly DetachableOrganSystem _detach = default!;
    [Dependency] private readonly BodySystem _body = default!;
    [Dependency] private readonly StandingStateSystem _standing = default!;
    [Dependency] private readonly SharedInteractionSystem _interaction = default!;
    [Dependency] private readonly DamageableSystem _damage = default!;
    [Dependency] private readonly IPrototypeManager _prototype = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    private static readonly ProtoId<DamageTypePrototype> Cut = "Slash";
    private static readonly ProtoId<DamageTypePrototype> Puncture = "Piercing";

    private void InitializeMedicine()
    {
        SubscribeLocalEvent<DreamFallFighterComponent, DreamFallOperationEvent>(FinishOperation);
    }

    public string BloodReport(EntityUid patient) => Loc.GetString("df-med-blood",
        ("blood", (int)Math.Round(_blood.GetBloodLevel(patient) * 100)),
        ("bleeding", (int)Math.Ceiling(EntityManager.System<HealthSeveritySystem>().GetBleedPercent(patient) * 100)));

    private string[] InjuryReport(DreamFallFighterComponent fighter)
    {
        var result = new List<string>();
        foreach (var zone in Enum.GetValues<StrikeZone>())
        {
            var i = (int)zone;
            if (fighter.Missing[i])
                result.Add(Loc.GetString("df-med-missing", ("zone", DreamFallVerbSystem.ZoneName(zone))));
            if (fighter.Surgery[i] != 0)
                result.Add(Loc.GetString("df-med-stage-" + fighter.Surgery[i], ("zone", DreamFallVerbSystem.ZoneName(zone))));
        }
        return result.ToArray();
    }

    private static bool IsLimb(StrikeZone zone) =>
        zone is StrikeZone.LeftArm or StrikeZone.RightArm or StrikeZone.LeftLeg or StrikeZone.RightLeg;

    private static void RecordWound(float[] values, StrikeZone zone, float amount)
    {
        var slot = (int)zone;
        if (amount > 0)
        {
            values[slot] += amount;
            return;
        }
        // Prefer the selected wound, then reconcile any remaining healing with global damage.
        var remainder = Math.Max(0, -amount - values[slot]);
        values[slot] = Math.Max(0, values[slot] + amount);
        for (var i = 0; i < values.Length && remainder > 0; i++)
        {
            var healed = Math.Min(remainder, values[i]);
            values[i] -= healed;
            remainder -= healed;
        }
    }

    private bool Sever(Entity<DreamFallFighterComponent> patient, StrikeZone zone)
    {
        if (patient.Comp.Missing[(int)zone])
            return false;
        var category = zone switch
        {
            StrikeZone.LeftArm => "ArmLeft",
            StrikeZone.RightArm => "ArmRight",
            StrikeZone.LeftLeg => "LegLeft",
            StrikeZone.RightLeg => "LegRight",
            _ => null,
        };
        if (category == null)
            return false;

        foreach (var (part, organ, detachable) in _body.EnumerateOrgans<DetachableOrganComponent>(patient.Owner))
        {
            if (organ.Category?.Id != category)
                continue;
            if (_detach.Detach((part, detachable)) == null)
                return false;
            _injuryAudio.PlayPvs(new Robust.Shared.Audio.SoundCollectionSpecifier("DreamFallSever"), patient.Owner);
            patient.Comp.Missing[(int)zone] = true;
            patient.Comp.Surgery[(int)zone] = 1;
            _blood.TryModifyBleedAmount(patient.Owner, 6);
            _speed.RefreshMovementSpeedModifiers(patient.Owner);
            _popup.PopupEntity(Loc.GetString("df-med-missing", ("zone", DreamFallVerbSystem.ZoneName(zone))), patient.Owner);
            return true;
        }
        return false;
    }

    internal void GetOperation(EntityUid patient, GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !_hands.TryGetActiveItem(args.User, out var tool) ||
            !TryComp<DreamFallInstrumentComponent>(tool, out var instrument))
            return;

        var user = args.User;
        var zone = CompOrNull<DreamFallFighterComponent>(user)?.Aim ?? StrikeZone.Torso;
        var text = Loc.GetString("df-med-" + instrument.Procedure.ToString().ToLowerInvariant(),
            ("zone", DreamFallVerbSystem.ZoneName(zone)));
        args.Verbs.Add(new Verb
        {
            Text = text,
            Act = () => StartOperation(user, patient, tool.Value, zone),
        });
    }

    private bool CanOperate(EntityUid user, EntityUid patient, EntityUid tool, StrikeZone zone,
        out DreamFallProcedure procedure)
    {
        procedure = default;
        if (!_hands.TryGetActiveItem(user, out var active) || active != tool ||
            !TryComp<DreamFallInstrumentComponent>(tool, out var instrument) ||
            !TryComp<DreamFallFighterComponent>(patient, out var fighter) ||
            !HasComp<BloodstreamComponent>(patient) || !HasComp<BloodstreamComponent>(user) ||
            !_interaction.InRangeUnobstructed(user, patient) ||
            (CompOrNull<DreamFallFighterComponent>(user)?.Aim ?? StrikeZone.Torso) != zone ||
            zone is StrikeZone.Arms or StrikeZone.Legs)
            return false;

        procedure = instrument.Procedure;
        var i = (int)zone;
        var stage = fighter.Surgery[i];
        var down = user != patient && _standing.IsDown(patient);
        return procedure switch
        {
            DreamFallProcedure.Incise => down && stage == 0 && !fighter.Missing[i],
            DreamFallProcedure.Clamp => stage == 1,
            DreamFallProcedure.Retract => down && stage == 2 && !fighter.Missing[i],
            DreamFallProcedure.Reduce => down && stage == 3 && fighter.Fracture &&
                zone is StrikeZone.LeftLeg or StrikeZone.RightLeg,
            DreamFallProcedure.Amputate => down && stage == 3 && IsLimb(zone) && !fighter.Missing[i],
            DreamFallProcedure.Suture => stage >= 2 || stage == 0 && fighter.Wounds(zone) > 0,
            DreamFallProcedure.Cauterize => stage == 1,
            _ => false,
        };
    }

    public bool StartOperation(EntityUid user, EntityUid patient, EntityUid tool, StrikeZone zone)
    {
        if (!CanOperate(user, patient, tool, zone, out var procedure))
        {
            _popup.PopupEntity(Loc.GetString("df-med-invalid"), patient, user);
            return false;
        }
        var seconds = procedure == DreamFallProcedure.Amputate ? 7f : 3f;
        if (TryComp<DreamFallFighterComponent>(user, out var doctor))
            seconds *= doctor.WorkTime("medicine");
        return _actions.TryStartDoAfter(new DoAfterArgs(EntityManager, user, seconds,
            new DreamFallOperationEvent { Zone = zone }, patient, patient, tool)
        {
            NeedHand = true,
            BreakOnMove = true,
            BreakOnDamage = true,
            DistanceThreshold = 1.5f,
        });
    }

    private void FinishOperation(Entity<DreamFallFighterComponent> patient, ref DreamFallOperationEvent args)
    {
        if (args.Cancelled || args.Handled || args.Used is not { } tool ||
            !CanOperate(args.User, patient.Owner, tool, args.Zone, out var procedure))
            return;

        args.Handled = true;
        var i = (int)args.Zone;
        var fighter = patient.Comp;
        switch (procedure)
        {
            case DreamFallProcedure.Incise:
                fighter.Surgery[i] = 1;
                _damage.ChangeDamage(patient.Owner, new DamageSpecifier(_prototype.Index(Cut), 3), true, origin: args.User);
                _blood.TryModifyBleedAmount(patient.Owner, 2);
                break;
            case DreamFallProcedure.Clamp:
            case DreamFallProcedure.Cauterize:
                fighter.Surgery[i] = 2;
                _blood.TryModifyBleedAmount(patient.Owner, -5);
                break;
            case DreamFallProcedure.Retract:
                fighter.Surgery[i] = 3;
                break;
            case DreamFallProcedure.Reduce:
                fighter.LegImpact = 5;
                fighter.Surgery[i] = 2;
                _speed.RefreshMovementSpeedModifiers(patient.Owner);
                break;
            case DreamFallProcedure.Amputate:
                if (!Sever(patient, args.Zone))
                    return;
                _injuryAudio.PlayPvs(new Robust.Shared.Audio.SoundPathSpecifier("/Audio/_DreamFall/amputate.ogg"), patient.Owner);
                break;
            case DreamFallProcedure.Suture:
                fighter.Surgery[i] = 0;
                var heal = new DamageSpecifier(_prototype.Index(Cut), -Math.Min(12f, fighter.Cuts[i])) +
                           new DamageSpecifier(_prototype.Index(Puncture), -Math.Min(8f, fighter.Punctures[i]));
                _damage.ChangeDamage(patient.Owner, heal, true, origin: args.User);
                _blood.TryModifyBleedAmount(patient.Owner, -2);
                break;
        }
        if (procedure != DreamFallProcedure.Amputate)
            _injuryAudio.PlayPvs(new Robust.Shared.Audio.SoundPathSpecifier(
                $"/Audio/_DreamFall/{procedure.ToString().ToLowerInvariant()}.ogg"), patient.Owner);
        _popup.PopupEntity(Loc.GetString("df-med-done", ("zone", DreamFallVerbSystem.ZoneName(args.Zone))), patient.Owner, args.User);
    }
}
