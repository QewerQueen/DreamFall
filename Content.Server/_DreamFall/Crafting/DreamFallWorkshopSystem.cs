using Content.Server._DreamFall.World;
using Content.Shared.StatusEffectNew;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._DreamFall.Crafting;

[RegisterComponent]
public sealed partial class DreamFallWorkshopComponent : Component
{
    [DataField(required: true)] public Dictionary<string, EntProtoId> Recipes = new();
    public EntProtoId? Product;
    public float Remaining;
}

[RegisterComponent]
public sealed partial class DreamFallClockComponent : Component;

public sealed partial class DreamFallWorkshopSystem : EntitySystem
{
    [Dependency] private DreamFallSurveySystem _power = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedStackSystem _stacks = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallWorkshopComponent, InteractUsingEvent>(Process);
        SubscribeLocalEvent<DreamFallClockComponent, InteractHandEvent>(ReadClock);
    }

    private void ReadClock(EntityUid uid, DreamFallClockComponent component, InteractHandEvent args)
    {
        if (args.Handled)
            return;
        args.Handled = true;
        var time = _timing.CurTime + TimeSpan.FromHours(8);
        _popup.PopupEntity($"{time.Hours:D2}:{time.Minutes:D2}", uid, args.User);
    }

    private void Process(EntityUid uid, DreamFallWorkshopComponent station, InteractUsingEvent args)
    {
        if (args.Handled || !_hands.IsHolding(args.User, args.Used) ||
            EntityManager.IsQueuedForDeletion(args.Used) ||
            MetaData(args.Used).EntityPrototype is not { } proto ||
            !station.Recipes.TryGetValue(proto.ID, out var product))
            return;

        args.Handled = true;
        if (station.Product != null)
        {
            _popup.PopupEntity(Loc.GetString("dreamfall-station-busy"), uid, args.User);
            return;
        }

        if (TryComp<StackComponent>(args.Used, out var stack))
        {
            if (!_stacks.TryUse((args.Used, stack), 1))
                return;
        }
        else
            QueueDel(args.Used);

        station.Product = product;
        station.Remaining = _power.IsPowered(uid) ? 2f : 4f;
        if (_status.HasStatusEffect(args.User, "DreamFallPylonIntelligenceStatus"))
            station.Remaining *= 0.75f;
        _popup.PopupEntity(Loc.GetString("dreamfall-station-time", ("seconds", station.Remaining)), uid, args.User);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var query = EntityQueryEnumerator<DreamFallWorkshopComponent>();
        while (query.MoveNext(out var uid, out var station))
        {
            if (station.Product is not { } output)
                continue;
            station.Remaining -= frameTime;
            if (station.Remaining > 0)
                continue;
            station.Product = null;
            SpawnAtPosition(output, Transform(uid).Coordinates);
        }
    }
}
