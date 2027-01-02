using Content.Server._DreamFall.Combat;
using Content.Shared.Ghost.Components;
using Content.Shared.Stunnable;
using Robust.Shared.Player;
using Robust.Server.GameObjects;
using Content.Shared._DreamFall.Levels;
using Content.Shared.Buckle.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Maps;
using Content.Shared.Physics;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Systems;
using Content.Shared.StepTrigger.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._DreamFall.Levels;

public sealed partial class DreamFallFloorSystem : EntitySystem
{
    [Dependency] private SharedMapSystem _maps = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private DamageableSystem _damage = default!;
    [Dependency] private PullingSystem _pulling = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private DreamFallCombatSystem _combat = default!;
    [Dependency] private SharedStunSystem _stuns = default!;
    private static readonly ProtoId<DamageTypePrototype> Blunt = "Blunt";

    private readonly Queue<(EntityUid Hole, EntityUid Subject)> _falls = new();
    private float _refresh;
    [Dependency] private SharedViewSubscriberSystem _subscriptions = default!;

    private sealed class Viewpoint(EntityUid camera)
    {
        public readonly EntityUid Camera = camera;
        public readonly HashSet<ICommonSession> Viewers = new();
    }

    private readonly Dictionary<EntityUid, Viewpoint> _views = new();

    private void ReleaseView(EntityUid opening)
    {
        if (!_views.Remove(opening, out var old) || TerminatingOrDeleted(old.Camera))
            return;
        foreach (var player in old.Viewers)
            _subscriptions.RemoveViewSubscriber(old.Camera, player);
        QueueDel(old.Camera);
    }

    private void RefreshView(EntityUid opening, EntityCoordinates landing)
    {
        var transform = Transform(opening);
        var viewers = new HashSet<ICommonSession>();
        var players = EntityQueryEnumerator<ActorComponent, TransformComponent>();
        while (players.MoveNext(out _, out var actor, out var player))
        {
            if (player.GridUid == transform.GridUid &&
                (_transform.GetWorldPosition(player) - _transform.GetWorldPosition(transform)).LengthSquared() <= 49)
                viewers.Add(actor.PlayerSession);
        }

        if (viewers.Count == 0)
        {
            ReleaseView(opening);
            _appearance.SetData(opening, DreamFallView.Viewpoint, NetEntity.Invalid);
            return;
        }
        if (!_views.TryGetValue(opening, out var view) || TerminatingOrDeleted(view.Camera)
            || Transform(view.Camera).Coordinates != landing)
        {
            ReleaseView(opening);
            view = new Viewpoint(SpawnAtPosition(null, landing));
            _views[opening] = view;
            _appearance.SetData(opening, DreamFallView.Viewpoint, GetNetEntity(view.Camera));
        }
        foreach (var old in view.Viewers)
        {
            if (!viewers.Contains(old))
                _subscriptions.RemoveViewSubscriber(view.Camera, old);
        }
        foreach (var player in viewers)
        {
            if (!view.Viewers.Contains(player))
                _subscriptions.AddViewSubscriber(view.Camera, player);
        }
        view.Viewers.Clear();
        view.Viewers.UnionWith(viewers);
    }

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallOpeningComponent, ComponentShutdown>((uid, _, _) => ReleaseView(uid));
        SubscribeLocalEvent<DreamFallOpeningComponent, StepTriggerAttemptEvent>(OnAttempt);
        SubscribeLocalEvent<DreamFallOpeningComponent, StepTriggeredOnEvent>(OnStep);
        SubscribeLocalEvent<DreamFallFloorComponent, ComponentShutdown>(OnRemove);
    }

    public bool Link(EntityUid upper, EntityUid lower)
    {
        if (!HasComp<MapGridComponent>(upper) || !HasComp<MapGridComponent>(lower) ||
            Transform(upper).MapID == Transform(lower).MapID ||
            TryComp<DreamFallFloorComponent>(upper, out var top) && top.Below != null ||
            TryComp<DreamFallFloorComponent>(lower, out var bottom) && bottom.Above != null)
            return false;

        for (EntityUid? next = lower; next != null;)
        {
            if (next == upper)
                return false;
            next = CompOrNull<DreamFallFloorComponent>(next)?.Below;
        }

        EnsureComp<DreamFallFloorComponent>(upper).Below = lower;
        EnsureComp<DreamFallFloorComponent>(lower).Above = upper;
        _refresh = 0;
        return true;
    }

    private void OnRemove(Entity<DreamFallFloorComponent> ent, ref ComponentShutdown args)
    {
        if (TryComp<DreamFallFloorComponent>(ent.Comp.Above, out var above))
            above.Below = null;
        if (TryComp<DreamFallFloorComponent>(ent.Comp.Below, out var below))
            below.Above = null;
        _refresh = 0;
    }

    private void OnAttempt(Entity<DreamFallOpeningComponent> ent, ref StepTriggerAttemptEvent args)
    {
        args.Continue = !InFlight(args.Tripper) && !Transform(args.Tripper).Anchored && !HasComp<GhostComponent>(args.Tripper);
    }

    private void OnStep(Entity<DreamFallOpeningComponent> ent, ref StepTriggeredOnEvent args)
    {
        // Changing a body’s map during the trigger's collision iteration is unsafe.
        _falls.Enqueue((ent.Owner, args.Tripper));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        UpdatePlanes(frameTime);
        while (_falls.TryDequeue(out var entry))
            Fall(entry.Hole, entry.Subject);

        _refresh -= frameTime;
        if (_refresh > 0)
            return;
        _refresh = 0.5f;
        var query = EntityQueryEnumerator<DreamFallOpeningComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            var valid = ResolveLanding(uid, out var landing, out var tile, out var depth, checkObstacles: false);
            if (valid)
                RefreshView(uid, landing);
            else
                ReleaseView(uid);
            _appearance.SetData(uid, DreamFallView.Floor, valid ? tile.TypeId : (ushort)0);
            _appearance.SetData(uid, DreamFallView.Variant, valid ? tile.Variant : (byte)0);
            _appearance.SetData(uid, DreamFallView.Depth, valid ? depth : 0);
        }
    }

    public bool ResolveLanding(EntityUid hole, out EntityCoordinates landing, out Tile tile, out int depth,
        bool checkObstacles = true)
    {
        landing = default;
        tile = default;
        depth = 0;
        var origin = Transform(hole);
        if (!origin.Anchored || origin.GridUid is not { } grid || !TryComp<MapGridComponent>(grid, out var source))
            return false;
        var cell = _maps.CoordinatesToTile(grid, source, origin.Coordinates);
        while (TryComp<DreamFallFloorComponent>(grid, out var floor) && floor.Below is { } next)
        {
            if (!TryComp<MapGridComponent>(next, out var target) ||
                !_maps.TryGetTileRef(next, target, cell, out var location) || location.Tile.IsEmpty ||
                checkObstacles && _turf.IsTileBlocked(location, CollisionGroup.Impassable))
                return false;

            depth++;
            grid = next;
            var open = false;
            foreach (var entity in _maps.GetAnchoredEntities(next, target, cell))
            {
                if (HasComp<DreamFallOpeningComponent>(entity))
                    open = true;
            }
            if (open)
                continue;

            landing = _maps.GridTileToLocal(next, target, cell);
            tile = location.Tile;
            return true;
        }
        return false;
    }

    private void Fall(EntityUid hole, EntityUid subject)
    {
        if (TerminatingOrDeleted(hole) || TerminatingOrDeleted(subject) || InFlight(subject) ||
            HasComp<GhostComponent>(subject) || !HasComp<DreamFallOpeningComponent>(hole) ||
            Transform(subject).Anchored || Transform(subject).GridUid != Transform(hole).GridUid ||
            TryComp<BuckleComponent>(subject, out var buckle) && buckle.Buckled ||
            !ResolveLanding(hole, out var landing, out _, out var depth))
            return;

        Land(subject, landing, depth);
    }

    private void Land(EntityUid subject, EntityCoordinates landing, int depth)
    {
        if (TryComp<PullableComponent>(subject, out var pulled) && pulled.BeingPulled)
            _pulling.TryStopPull(subject, pulled);
        if (TryComp<PullerComponent>(subject, out var puller) &&
            TryComp<PullableComponent>(puller.Pulling, out var other))
            _pulling.TryStopPull(puller.Pulling.Value, other);

        _transform.SetCoordinates(subject, landing);
        if (HasComp<Content.Shared.Movement.Components.InputMoverComponent>(subject))
        {
            _stuns.TryKnockdown(subject, TimeSpan.FromSeconds(Math.Min(6, 2 * depth)), force: true);
            EntityManager.System<Robust.Shared.Audio.Systems.SharedAudioSystem>()
                .PlayPvs(new Robust.Shared.Audio.SoundPathSpecifier("/Audio/_DreamFall/fall.ogg"), subject);
        }
        if (TryComp<DamageableComponent>(subject, out var body) &&
            _damage.TryChangeDamage((subject, body),
                new DamageSpecifier(_prototypes.Index(Blunt), 12 * depth), out var actual))
            _combat.RecordLanding(subject, actual);
    }
}
