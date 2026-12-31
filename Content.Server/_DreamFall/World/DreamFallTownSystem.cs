using Content.Shared.Doors.Systems;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Paper;
using Content.Shared.StatusEffectNew;
using Content.Shared.StepTrigger.Systems;
using Robust.Shared.Prototypes;

namespace Content.Server._DreamFall.World;

[RegisterComponent]
public sealed partial class DreamFallVaultComponent : Component
{
    // One communal cash box per building, deliberately round-local.
    public readonly Stack<EntProtoId> Coins = new();
}

[RegisterComponent]
public sealed partial class DreamFallLeverComponent : Component
{
    [DataField] public EntityUid? Gate;
}

[RegisterComponent]
public sealed partial class DreamFallRelayComponent : Component
{
    [DataField] public string Channel = "mail";
}

[RegisterComponent]
public sealed partial class DreamFallShrineComponent : Component
{
    [DataField(required: true)] public EntProtoId Effect;
    [DataField] public float Seconds = 60;
    [DataField] public int Charges = 8;
}

[RegisterComponent]
public sealed partial class DreamFallSeedItemComponent : Component
{
    [DataField(required: true)] public EntProtoId Effect;
}

[RegisterComponent]
public sealed partial class DreamFallSeedComponent : Component
{
    [DataField(required: true)] public EntProtoId Shrine;
}

public sealed partial class DreamFallTownSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private SharedDoorSystem _doors = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallRelayComponent, InteractUsingEvent>(PostLetter);
        SubscribeLocalEvent<DreamFallShrineComponent, InteractHandEvent>(Bless);
        SubscribeLocalEvent<DreamFallSeedComponent, InteractUsingEvent>(Plant);
        SubscribeLocalEvent<DreamFallVaultComponent, InteractUsingEvent>(Deposit);
        SubscribeLocalEvent<DreamFallVaultComponent, InteractHandEvent>(Withdraw);
        SubscribeLocalEvent<DreamFallLeverComponent, InteractHandEvent>(UseLever);
        SubscribeLocalEvent<DreamFallLeverComponent, StepTriggerAttemptEvent>(TestPlate);
        SubscribeLocalEvent<DreamFallLeverComponent, StepTriggeredOnEvent>(PressPlate);
    }

    private void Plant(EntityUid uid, DreamFallSeedComponent soil, InteractUsingEvent args)
    {
        if (args.Handled || !_hands.IsHolding(args.User, args.Used) ||
            EntityManager.IsQueuedForDeletion(args.Used) || EntityManager.IsQueuedForDeletion(uid) ||
            !TryComp<DreamFallSeedItemComponent>(args.Used, out var seed))
            return;
        args.Handled = true;
        var shrine = SpawnAtPosition(soil.Shrine, Transform(uid).Coordinates);
        Comp<DreamFallShrineComponent>(shrine).Effect = seed.Effect;
        QueueDel(args.Used);
        QueueDel(uid);
    }

    private void Bless(EntityUid uid, DreamFallShrineComponent shrine, InteractHandEvent args)
    {
        if (args.Handled || shrine.Charges <= 0 || _status.HasStatusEffect(args.User, shrine.Effect))
            return;
        args.Handled = true;
        if (_status.TrySetStatusEffectDuration(args.User, shrine.Effect, TimeSpan.FromSeconds(shrine.Seconds)))
        {
            shrine.Charges--;
            _popup.PopupEntity(Loc.GetString("dreamfall-blessing", ("charges", shrine.Charges)), uid, args.User);
        }
    }

    private void PostLetter(EntityUid uid, DreamFallRelayComponent relay, InteractUsingEvent args)
    {
        if (args.Handled || !HasComp<PaperComponent>(args.Used) || !_hands.IsHolding(args.User, args.Used))
            return;
        args.Handled = true;
        var source = Transform(uid);
        var nearest = float.PositiveInfinity;
        EntityUid? destination = null;
        var query = EntityQueryEnumerator<DreamFallRelayComponent, TransformComponent>();
        while (query.MoveNext(out var other, out var partner, out var xform))
        {
            if (other == uid || relay.Channel != partner.Channel || source.GridUid != xform.GridUid ||
                source.MapUid != xform.MapUid || EntityManager.IsQueuedForDeletion(other))
                continue;
            var distance = (_transform.GetWorldPosition(xform) - _transform.GetWorldPosition(source)).LengthSquared();
            if (distance >= nearest)
                continue;
            destination = other;
            nearest = distance;
        }
        if (destination is not { } receiver || !_hands.TryDrop(args.User, args.Used))
        {
            _popup.PopupEntity(Loc.GetString("dreamfall-post-unavailable"), uid, args.User);
            return;
        }
        _transform.SetCoordinates(args.Used, Transform(receiver).Coordinates);
        _popup.PopupEntity(Loc.GetString("dreamfall-post-sent"), uid, args.User);
    }

    private void Deposit(EntityUid uid, DreamFallVaultComponent vault, InteractUsingEvent args)
    {
        if (args.Handled || !_hands.IsHolding(args.User, args.Used) ||
            EntityManager.IsQueuedForDeletion(args.Used) ||
            MetaData(args.Used).EntityPrototype?.ID is not { } id ||
            id is not ("DreamFallCopper" or "DreamFallSilver" or "DreamFallGold"))
            return;

        args.Handled = true;
        vault.Coins.Push(id);
        QueueDel(args.Used);
        Balance(uid, vault, args.User);
    }

    private void Withdraw(EntityUid uid, DreamFallVaultComponent vault, InteractHandEvent args)
    {
        if (args.Handled)
            return;
        args.Handled = true;
        if (vault.Coins.TryPop(out var coin))
            SpawnAtPosition(coin, Transform(uid).Coordinates);
        Balance(uid, vault, args.User);
    }

    private void Balance(EntityUid uid, DreamFallVaultComponent vault, EntityUid user) =>
        _popup.PopupEntity(Loc.GetString("dreamfall-vault", ("count", vault.Coins.Count)), uid, user);

    private void UseLever(EntityUid uid, DreamFallLeverComponent lever, InteractHandEvent args)
    {
        if (args.Handled)
            return;
        args.Handled = true;
        if (!Toggle(lever, args.User))
            _popup.PopupEntity(Loc.GetString("dreamfall-lever-blocked"), uid, args.User);
    }

    private void TestPlate(Entity<DreamFallLeverComponent> ent, ref StepTriggerAttemptEvent args)
    {
        args.Continue = !Transform(args.Tripper).Anchored;
    }

    private void PressPlate(Entity<DreamFallLeverComponent> ent, ref StepTriggeredOnEvent args) =>
        Toggle(ent.Comp, args.Tripper);

    private bool Toggle(DreamFallLeverComponent lever, EntityUid user) =>
        lever.Gate is { } gate && !TerminatingOrDeleted(gate) && _doors.TryToggleDoor(gate, user: user);
}
