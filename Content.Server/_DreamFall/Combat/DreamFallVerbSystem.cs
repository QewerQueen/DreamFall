using Content.Shared._DreamFall.Combat;
using Content.Shared.Body.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Content.Shared.Weapons.Melee;

namespace Content.Server._DreamFall.Combat;

public sealed partial class DreamFallVerbSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallParryComponent, GetVerbsEvent<Verb>>(GetAimVerbs);
        SubscribeLocalEvent<DreamFallFighterComponent, GetVerbsEvent<Verb>>(GetExamineVerb);
    }

    private void GetAimVerbs(EntityUid blade, DreamFallParryComponent component, GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !_hands.IsHolding(args.User, blade) ||
            !HasComp<BloodstreamComponent>(args.User))
            return;

        var category = new VerbCategory("dreamfall-aim", null);
        foreach (var zone in Enum.GetValues<StrikeZone>())
        {
            var label = ZoneName(zone);
            args.Verbs.Add(new Verb
            {
                Category = category,
                Text = label,
                Act = () =>
                {
                    if (!_hands.IsHolding(args.User, blade))
                        return;
                    EnsureComp<DreamFallFighterComponent>(args.User).Aim = zone;
                    EntityManager.System<SharedAppearanceSystem>().SetData(args.User, DreamFallCombatVisual.Aim, zone);
                    _popup.PopupEntity(Loc.GetString("dreamfall-aim-selected", ("zone", label)), args.User, args.User);
                }
            });
        }
    }

    public static string ZoneName(StrikeZone zone) =>
        Robust.Shared.Localization.Loc.GetString("dreamfall-zone-" + zone.ToString().ToLowerInvariant());

    private void GetExamineVerb(EntityUid target, DreamFallFighterComponent fighter, GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract || !HasComp<BloodstreamComponent>(args.User))
            return;
        EntityManager.System<DreamFallCombatSystem>().GetOperation(target, args);
        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("dreamfall-check-injuries"),
            Act = () =>
            {
                var lines = new List<string> { EntityManager.System<DreamFallCombatSystem>().BloodReport(target) };
                foreach (var zone in Enum.GetValues<StrikeZone>())
                {
                    var severity = fighter.Wounds(zone);
                    if (fighter.Missing[(int)zone])
                        lines.Add(Loc.GetString("df-med-missing", ("zone", ZoneName(zone))));
                    if (fighter.Surgery[(int)zone] > 0)
                        lines.Add(Loc.GetString("df-med-stage-" + fighter.Surgery[(int)zone], ("zone", ZoneName(zone))));
                    if (severity > 0)
                        lines.Add(Loc.GetString("dreamfall-cut", ("zone", ZoneName(zone)), ("amount", MathF.Ceiling(severity))));
                }
                if (fighter.LegImpact > 0)
                    lines.Add(Loc.GetString(fighter.Fracture ? "dreamfall-broken-leg" : "dreamfall-bruised-leg"));
                if (lines.Count == 1)
                    lines.Add(Loc.GetString("dreamfall-no-wounds"));
                _popup.PopupEntity(string.Join("\n", lines), target, args.User);
            }
        });
    }
}
