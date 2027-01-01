using Content.Shared._DreamFall.Levels;
using Content.Shared.Administration;
using Content.Shared.Ghost.Components;
using Content.Shared.Movement.Components;
using Robust.Shared.Console;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;

namespace Content.Server._DreamFall.Levels;

[AnyCommand]
public sealed partial class FloorViewCommand : IConsoleCommand
{
    [Dependency] private IEntityManager _entities = default!;
    public string Command => "dflevel";
    public string Description => Loc.GetString("df-level-command");
    public string Help => "dflevel look|up|down";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player?.AttachedEntity is not { } uid || args.Length != 1)
            return;
        var system = _entities.System<DreamFallFloorSystem>();
        if (args[0] == "look")
        {
            if (!system.ToggleLook(uid, shell.Player))
                shell.WriteError(Loc.GetString("df-level-covered"));
        }
        else if ((args[0] == "up" || args[0] == "down") && !system.MoveGhost(uid, args[0] == "up"))
            shell.WriteError(Loc.GetString("df-level-limit"));
    }
}

public sealed partial class DreamFallFloorSystem
{
    private readonly Dictionary<EntityUid, (ICommonSession Session, EntityUid Camera)> _lookouts = new();

    private EntityUid? Adjacent(TransformComponent position, bool up)
    {
        if (!TryComp<DreamFallPlaneComponent>(position.MapUid, out var plane) ||
            !TryComp<DreamFallFloorComponent>(plane.Grid, out var floor))
            return null;
        return up ? floor.Above : floor.Below;
    }

    public bool MoveGhost(EntityUid uid, bool up)
    {
        if (!HasComp<GhostComponent>(uid) || Adjacent(Transform(uid), up) is not { } grid ||
            !TryComp<TransformComponent>(grid, out var target) || target.MapUid is not { } map)
            return false;
        var point = _transform.GetWorldPosition(uid);
        _transform.SetCoordinates(uid, new EntityCoordinates(map, point));
        return true;
    }

    public bool CanLookUp(EntityUid uid, out EntityCoordinates view)
    {
        view = default;
        if (TerminatingOrDeleted(uid) || HasComp<GhostComponent>(uid) || !HasComp<InputMoverComponent>(uid) ||
            Adjacent(Transform(uid), true) is not { } upper || !TryComp<MapGridComponent>(upper, out var grid))
            return false;
        var point = _transform.GetWorldPosition(uid);
        var cell = new Vector2i((int)MathF.Floor(point.X), (int)MathF.Floor(point.Y));
        if (_maps.TryGetTileRef(upper, grid, cell, out var tile) && !tile.Tile.IsEmpty)
        {
            var open = false;
            foreach (var anchor in _maps.GetAnchoredEntities(upper, grid, cell))
            {
                if (HasComp<DreamFallOpeningComponent>(anchor) ||
                    HasComp<Content.Server._DreamFall.World.DreamFallLandingComponent>(anchor))
                {
                    open = true;
                    break;
                }
            }
            if (!open)
                return false;
        }

        view = new EntityCoordinates(upper, point);
        return true;
    }

    public bool ToggleLook(EntityUid uid, ICommonSession session)
    {
        if (session.AttachedEntity != uid)
            return false;
        if (_lookouts.ContainsKey(uid))
        {
            EndLook(uid);
            return true;
        }
        if (!CanLookUp(uid, out var coords))
            return false;

        var camera = SpawnAtPosition(null, coords);
        _subscriptions.AddViewSubscriber(camera, session);
        _lookouts[uid] = (session, camera);
        var state = EnsureComp<DreamFallLookingUpComponent>(uid);
        state.UpperGrid = coords.EntityId;
        Dirty(uid, state);
        return true;
    }

    private void RefreshLookouts()
    {
        foreach (var (uid, current) in _lookouts)
        {
            if (current.Session.AttachedEntity != uid || TerminatingOrDeleted(current.Camera) ||
                !CanLookUp(uid, out var coords) ||
                CompOrNull<DreamFallLookingUpComponent>(uid)?.UpperGrid != coords.EntityId)
            {
                EndLook(uid);
                continue;
            }
            if (Transform(current.Camera).Coordinates != coords)
                _transform.SetCoordinates(current.Camera, coords);
        }
    }

    private void EndLook(EntityUid uid)
    {
        if (!_lookouts.Remove(uid, out var current))
            return;
        if (!TerminatingOrDeleted(uid))
            RemComp<DreamFallLookingUpComponent>(uid);
        if (!TerminatingOrDeleted(current.Camera))
        {
            _subscriptions.RemoveViewSubscriber(current.Camera, current.Session);
            QueueDel(current.Camera);
        }
    }
}
