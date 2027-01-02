using Content.Server._DreamFall.World;
using Content.Shared._DreamFall.Levels;
using Content.Shared.Buckle.Components;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Physics;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics.Components;
using Robust.Shared.Player;

namespace Content.Server._DreamFall.Levels;

public sealed partial class DreamFallFloorSystem
{
    private readonly Dictionary<(ICommonSession Session, EntityUid Grid), EntityUid> _observers = new();
    private readonly HashSet<(ICommonSession Session, EntityUid Grid)> _watching = new();
    private sealed class Traverse(EntityUid start, EntityUid target, Vector2i cell, System.Numerics.Vector2 direction, float sign)
    {
        public readonly EntityUid Start = start;
        public readonly EntityUid Target = target;
        public readonly Vector2i Cell = cell;
        public readonly System.Numerics.Vector2 Direction = direction;
        public readonly float Sign = sign;
    }

    private readonly Dictionary<EntityUid, Traverse> _onSteps = new();
    private readonly HashSet<EntityUid> _stepping = new();
    private float _planeTimer;
    private float _cameraTimer;

    public void EnablePlane(Entity<MapGridComponent> grid, EntityUid? below)
    {
        var map = Transform(grid.Owner).MapUid!.Value;
        var plane = EnsureComp<DreamFallPlaneComponent>(map);
        plane.Grid = grid.Owner;
        plane.Height = below == null ? -1 : CompOrNull<DreamFallFloorComponent>(grid.Owner)?.Above == null ? 1 : 0;
        plane.LowerGrid = below;
        Dirty(map, plane);
    }

    // A single anchored stair supplies both directions. Cache only the return
    // cells. A stair can support a walker in an otherwise open upper tile.
    private readonly Dictionary<(EntityUid Grid, Vector2i Cell), EntityUid> _returns = new();
    [Dependency] private readonly Content.Shared.Teleportation.Systems.LinkedEntitySystem _links = default!;

    private void RefreshStairs()
    {
        _returns.Clear();
        var stairs = EntityQueryEnumerator<DreamFallLandingComponent, TransformComponent>();
        while (stairs.MoveNext(out var id, out var stair, out var transform))
        {
            if (stair.Target.IsValid() || !transform.Anchored || transform.GridUid is not { } grid ||
                _links.GetLink(id, out _) || !TryComp<MapGridComponent>(grid, out var source) ||
                CompOrNull<DreamFallFloorComponent>(grid)?.Above is not { } above)
                continue;

            var cell = _maps.CoordinatesToTile(grid, source, transform.Coordinates);
            _returns[(above, cell)] = id;
        }
    }

    private bool TryStair(EntityUid grid, MapGridComponent source, Vector2i cell, out EntityUid destination)
    {
        destination = default;
        if (_returns.TryGetValue((grid, cell), out var lower) &&
            TryComp<TransformComponent>(lower, out var transform) && transform.Anchored &&
            transform.GridUid is { } below && CompOrNull<DreamFallFloorComponent>(grid)?.Below == below &&
            !_links.GetLink(lower, out _))
        {
            destination = below;
            return true;
        }

        foreach (var anchor in _maps.GetAnchoredEntities(grid, source, cell))
        {
            if (!TryComp<DreamFallLandingComponent>(anchor, out var stair))
                continue;
            if (stair.Target.IsValid())
            {
                destination = stair.Target;
                return true;
            }
            if (CompOrNull<DreamFallFloorComponent>(grid)?.Above is not { } upper ||
                !_returns.TryGetValue((upper, cell), out var origin) || origin != anchor)
                continue;
            destination = upper;
            return true;
        }
        return false;
    }

    private void UpdatePlanes(float dt)
    {
        _planeTimer -= dt;
        _cameraTimer -= dt;
        if (_planeTimer > 0)
            return;
        _planeTimer = 0.05f;
        if (_cameraTimer <= 0)
        {
            _cameraTimer = 0.25f;
            RefreshObservers();
            RefreshLookouts();
        }

        RefreshStairs();
        _stepping.Clear();
        var planes = EntityQueryEnumerator<DreamFallPlaneComponent>();
        if (!planes.MoveNext(out _, out _))
        {
            ClearSteps();
            return;
        }

        var bodies = EntityQueryEnumerator<PhysicsComponent, TransformComponent>();
        while (bodies.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.Anchored || HasComp<Content.Shared.Ghost.Components.GhostComponent>(uid) || xform.MapUid is not { } map ||
                !TryComp<DreamFallPlaneComponent>(map, out var plane) ||
                xform.ParentUid != map && xform.ParentUid != plane.Grid ||
                uid == plane.Grid || !TryComp<MapGridComponent>(plane.Grid, out var source) ||
                TryComp<BuckleComponent>(uid, out var buckle) && buckle.Buckled)
                continue;

            // Gravity resumes at the actual end of flight, including early impacts.
            if (InFlight(uid))
                continue;

            var position = _transform.WithEntityId(xform.Coordinates, plane.Grid);
            var cell = _maps.CoordinatesToTile(plane.Grid, source, position);
            var walker = HasComp<InputMoverComponent>(uid);
            var onReturn = walker && _returns.ContainsKey((plane.Grid, cell));
            if (!onReturn && (!_maps.TryGetTileRef(plane.Grid, source, cell, out var tile) || tile.Tile.IsEmpty))
            {
                var next = plane.LowerGrid;
                var depth = 0;
                while (next is { } lower && TryComp<MapGridComponent>(lower, out var grid) && ++depth <= 8)
                {
                    if (_maps.TryGetTileRef(lower, grid, cell, out var floor) && !floor.Tile.IsEmpty)
                    {
                        if (!_turf.IsTileBlocked(floor, CollisionGroup.Impassable))
                            Land(uid, new EntityCoordinates(lower, position.Position), depth);
                        break;
                    }
                    next = CompOrNull<DreamFallFloorComponent>(lower)?.Below;
                }
                continue;
            }

            if (!walker || !TryStair(plane.Grid, source, cell, out var destination) ||
                !TryComp<MapGridComponent>(destination, out var target) ||
                TryComp<PullableComponent>(uid, out var pulled) && pulled.BeingPulled ||
                TryComp<PullerComponent>(uid, out var puller) && puller.Pulling != null)
                continue;

            var solid = _maps.TryGetTileRef(destination, target, cell, out var dest) && !dest.Tile.IsEmpty;
            if (solid ? _turf.IsTileBlocked(dest, CollisionGroup.Impassable) : !_returns.ContainsKey((destination, cell)))
                continue;

            _stepping.Add(uid);
            var local = position.Position - _maps.GridTileToLocal(plane.Grid, source, cell).Position;
            if (!_onSteps.TryGetValue(uid, out var path) || path.Cell != cell ||
                (path.Start != plane.Grid && path.Target != plane.Grid))
            {
                // Ashford has approach paths on all four sides. Keep the entry axis until we leave.
                var direction = Math.Abs(local.X) > Math.Abs(local.Y)
                    ? new System.Numerics.Vector2(local.X > 0 ? -1 : 1, 0)
                    : new System.Numerics.Vector2(0, local.Y > 0 ? -1 : 1);
                var ascending = CompOrNull<DreamFallFloorComponent>(plane.Grid)?.Above == destination;
                path = new Traverse(plane.Grid, destination, cell, direction, ascending ? 1f : -1f);
                _onSteps[uid] = path;
            }

            var progress = Math.Clamp(0.5f + System.Numerics.Vector2.Dot(local, path.Direction), 0f, 1f);
            var motion = EnsureComp<DreamFallStairMotionComponent>(uid);
            var lift = path.Sign * 0.35f * (1f - Math.Abs(progress * 2f - 1f));
            if (Math.Abs(motion.Lift - lift) > 0.001f)
            {
                motion.Lift = lift;
                Dirty(uid, motion);
            }
            // Cross at the crest, with hysteresis for small corrections near the midpoint.
            if (plane.Grid == path.Start ? progress >= 0.5f : progress < 0.45f)
                _transform.SetCoordinates(uid, new EntityCoordinates(destination, position.Position));
        }
        ClearSteps();
    }

    private void ClearSteps()
    {
        foreach (var uid in _onSteps.Keys)
        {
            if (_stepping.Contains(uid))
                continue;
            _onSteps.Remove(uid);
            if (!TerminatingOrDeleted(uid))
                RemComp<DreamFallStairMotionComponent>(uid);
        }
    }

    private bool InFlight(EntityUid uid) =>
        TryComp<Content.Shared.Throwing.ThrownItemComponent>(uid, out var thrown) && !thrown.Landed;

    // Ashford grids share cell coordinates. Only columns still open through every
    // intervening floor can expose another level to the viewer.
    private readonly List<Vector2i> _openColumns = new();

    private void RefreshObservers()
    {
        _watching.Clear();
        var actors = EntityQueryEnumerator<ActorComponent, TransformComponent>();
        while (actors.MoveNext(out _, out var actor, out var xform))
        {
            if (!TryComp<DreamFallPlaneComponent>(xform.MapUid, out var plane) ||
                plane.LowerGrid == null || !TryComp<MapGridComponent>(plane.Grid, out var source))
                continue;

            var point = _transform.WithEntityId(xform.Coordinates, plane.Grid);
            var center = _maps.CoordinatesToTile(plane.Grid, source, point);
            _openColumns.Clear();
            for (var y = -14; y <= 14; y++)
            for (var x = -18; x <= 18; x++)
            {
                var cell = center + new Vector2i(x, y);
                if (!_maps.TryGetTileRef(plane.Grid, source, cell, out var tile) || tile.Tile.IsEmpty)
                    _openColumns.Add(cell);
            }

            var next = plane.LowerGrid;
            for (var depth = 0; depth < 8 && _openColumns.Count != 0 &&
                 next is { } lower && TryComp<MapGridComponent>(lower, out var target); depth++)
            {
                var before = _openColumns.Count;
                for (var i = before - 1; i >= 0; --i)
                {
                    if (!_maps.TryGetTileRef(lower, target, _openColumns[i], out var tile) || tile.Tile.IsEmpty)
                        continue;
                    _openColumns[i] = _openColumns[^1];
                    _openColumns.RemoveAt(_openColumns.Count - 1);
                }
                next = CompOrNull<DreamFallFloorComponent>(lower)?.Below;
                if (before == _openColumns.Count && next == null)
                    break;

                var session = actor.PlayerSession;
                var key = (session, lower);
                _watching.Add(key);
                var coords = new EntityCoordinates(lower, point.Position);
                if (!_observers.TryGetValue(key, out var camera) || TerminatingOrDeleted(camera))
                {
                    camera = SpawnAtPosition(null, coords);
                    _observers[key] = camera;
                    _subscriptions.AddViewSubscriber(camera, session);
                }
                else if (Transform(camera).Coordinates != coords)
                    _transform.SetCoordinates(camera, coords);
            }
        }

        foreach (var (key, camera) in _observers)
        {
            if (_watching.Contains(key))
                continue;
            _observers.Remove(key);
            if (TerminatingOrDeleted(camera))
                continue;
            _subscriptions.RemoveViewSubscriber(camera, key.Session);
            QueueDel(camera);
        }
    }
}
