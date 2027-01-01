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
    private readonly Dictionary<ICommonSession, EntityUid> _observers = new();
    private readonly HashSet<ICommonSession> _watching = new();
    private readonly HashSet<EntityUid> _onSteps = new();
    private readonly HashSet<EntityUid> _stepping = new();
    private float _planeTimer;
    private float _cameraTimer;

    public void EnablePlane(Entity<MapGridComponent> grid, EntityUid? below)
    {
        var map = Transform(grid.Owner).MapUid!.Value;
        var plane = EnsureComp<DreamFallPlaneComponent>(map);
        plane.Grid = grid.Owner;
        plane.LowerGrid = below;
        Dirty(map, plane);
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
        }

        _stepping.Clear();
        var planes = EntityQueryEnumerator<DreamFallPlaneComponent>();
        if (!planes.MoveNext(out _, out _))
        {
            _onSteps.Clear();
            return;
        }

        var bodies = EntityQueryEnumerator<PhysicsComponent, TransformComponent>();
        while (bodies.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.Anchored || xform.MapUid is not { } map ||
                !TryComp<DreamFallPlaneComponent>(map, out var plane) ||
                xform.ParentUid != map && xform.ParentUid != plane.Grid ||
                uid == plane.Grid || !TryComp<MapGridComponent>(plane.Grid, out var source) ||
                TryComp<BuckleComponent>(uid, out var buckle) && buckle.Buckled)
                continue;

            var position = _transform.WithEntityId(xform.Coordinates, plane.Grid);
            var cell = _maps.CoordinatesToTile(plane.Grid, source, position);
            if (!_maps.TryGetTileRef(plane.Grid, source, cell, out var tile) || tile.Tile.IsEmpty)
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

            if (!HasComp<InputMoverComponent>(uid))
                continue;

            foreach (var anchor in _maps.GetAnchoredEntities(plane.Grid, source, cell))
            {
                if (!TryComp<DreamFallLandingComponent>(anchor, out var stair))
                    continue;
                _stepping.Add(uid);
                if (_onSteps.Contains(uid) || !TryComp<MapGridComponent>(stair.Target, out var target) ||
                    !_maps.TryGetTileRef(stair.Target, target, cell, out var dest) || dest.Tile.IsEmpty ||
                    _turf.IsTileBlocked(dest, CollisionGroup.Impassable) ||
                    TryComp<PullableComponent>(uid, out var pulled) && pulled.BeingPulled ||
                    TryComp<PullerComponent>(uid, out var puller) && puller.Pulling != null)
                    break;

                // Hold until the actor leaves the paired tread, regardless of walking direction.
                _transform.SetCoordinates(uid, new EntityCoordinates(stair.Target, position.Position));
                break;
            }
        }
        _onSteps.Clear();
        _onSteps.UnionWith(_stepping);
    }

    // One moving PVS origin per viewer, independent of the number of exposed cells.
    private void RefreshObservers()
    {
        _watching.Clear();
        var actors = EntityQueryEnumerator<ActorComponent, TransformComponent>();
        while (actors.MoveNext(out _, out var actor, out var xform))
        {
            if (!TryComp<DreamFallPlaneComponent>(xform.MapUid, out var plane) ||
                plane.LowerGrid is not { } lower || !TryComp<MapGridComponent>(lower, out var target) ||
                !TryComp<MapGridComponent>(plane.Grid, out var source))
                continue;

            var point = _transform.WithEntityId(xform.Coordinates, plane.Grid);
            var center = _maps.CoordinatesToTile(plane.Grid, source, point);
            var exposed = false;
            for (var y = -10; y <= 10 && !exposed; y++)
            for (var x = -12; x <= 12; x++)
            {
                var cell = center + new Vector2i(x, y);
                if ((!_maps.TryGetTileRef(plane.Grid, source, cell, out var tile) || tile.Tile.IsEmpty) &&
                    _maps.TryGetTileRef(lower, target, cell, out var other) && !other.Tile.IsEmpty)
                {
                    exposed = true;
                    break;
                }
            }
            if (!exposed)
                continue;

            var session = actor.PlayerSession;
            _watching.Add(session);
            var coords = new EntityCoordinates(lower, point.Position);
            if (!_observers.TryGetValue(session, out var camera) || TerminatingOrDeleted(camera))
            {
                camera = SpawnAtPosition(null, coords);
                _observers[session] = camera;
                _subscriptions.AddViewSubscriber(camera, session);
            }
            else if (Transform(camera).Coordinates != coords)
                _transform.SetCoordinates(camera, coords);
        }
        foreach (var (session, camera) in _observers)
        {
            if (_watching.Contains(session))
                continue;
            _observers.Remove(session);
            if (TerminatingOrDeleted(camera))
                continue;
            _subscriptions.RemoveViewSubscriber(camera, session);
            QueueDel(camera);
        }
    }
}
