using Content.Shared.Body.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.StepTrigger.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._DreamFall.World;

using Robust.Shared.Random;

[RegisterComponent]
public sealed partial class DreamFallPlantComponent : Component
{
    [DataField(required: true)] public EntProtoId Produce;
    [DataField] public float Regrow = 180;
    public TimeSpan Ready;
}

[RegisterComponent]
public sealed partial class DreamFallHazardComponent : Component
{
    [DataField(required: true)] public ProtoId<DamageTypePrototype> Kind;
    [DataField(required: true)] public int Amount;
    [DataField] public float Cooldown;
    public TimeSpan Ready;
}

public sealed partial class DreamFallWildernessSystem : EntitySystem
{
    [Dependency] private readonly IRobustRandom _harvestRandom = default!;
    [Dependency] private Content.Shared.StatusEffectNew.StatusEffectsSystem _status = default!;
    [Dependency] private IGameTiming _time = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private DamageableSystem _damage = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallPlantComponent, InteractHandEvent>(Harvest);
        SubscribeLocalEvent<DreamFallHazardComponent, StepTriggerAttemptEvent>(Attempt);
        SubscribeLocalEvent<DreamFallHazardComponent, StepTriggeredOnEvent>(Trigger);
    }

    private void Harvest(EntityUid uid, DreamFallPlantComponent plant, InteractHandEvent args)
    {
        if (args.Handled || TerminatingOrDeleted(uid) || EntityManager.IsQueuedForDeletion(uid))
            return;
        args.Handled = true;
        if (plant.Ready > _time.CurTime)
        {
            _popup.PopupEntity(Loc.GetString("dreamfall-growing"), uid, args.User);
            return;
        }
        plant.Ready = _time.CurTime + TimeSpan.FromSeconds(Math.Max(1, plant.Regrow));
        SpawnAtPosition(plant.Produce, Transform(uid).Coordinates);
        var bonus = TryComp<Combat.DreamFallFighterComponent>(args.User, out var gatherer)
            ? Math.Clamp((gatherer.Fortune - 10) * 0.03f + gatherer.Skills.GetValueOrDefault("farming") * 0.005f, 0f, 0.6f)
            : 0f;
        if (_status.HasStatusEffect(args.User, "DreamFallPylonFortuneStatus") || bonus > 0f && _harvestRandom.Prob(bonus))
            SpawnAtPosition(plant.Produce, Transform(uid).Coordinates);
        if (plant.Regrow <= 0)
            QueueDel(uid);
    }

    private void Attempt(Entity<DreamFallHazardComponent> ent, ref StepTriggerAttemptEvent args)
    {
        args.Continue = HasComp<BloodstreamComponent>(args.Tripper) &&
            !_status.HasStatusEffect(args.Tripper, "DreamFallPylonStealthStatus");
    }

    private void Trigger(Entity<DreamFallHazardComponent> ent, ref StepTriggeredOnEvent args)
    {
        if (ent.Comp.Ready > _time.CurTime || !TryComp<DamageableComponent>(args.Tripper, out var body))
            return;
        ent.Comp.Ready = _time.CurTime + TimeSpan.FromSeconds(ent.Comp.Cooldown);
        _damage.TryChangeDamage((args.Tripper, body),
            new DamageSpecifier(_prototypes.Index(ent.Comp.Kind), ent.Comp.Amount), out _);
    }
}
