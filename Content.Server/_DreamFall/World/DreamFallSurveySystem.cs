using Content.Server._DreamFall.Levels;
using Content.Shared._DreamFall;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Shared.Map.Components;
using Robust.Shared.Timing;

namespace Content.Server._DreamFall.World;

[RegisterComponent]
public sealed partial class DreamFallDeviceComponent : Component
{
    [DataField(required: true)] public string Device = "";
    public bool Active;
    public TimeSpan NextUse;
}

[RegisterComponent]
public sealed partial class DreamFallViewComponent : Component
{
    public EntityUid Camera;
    public TimeSpan End;
}

public sealed partial class DreamFallSurveySystem : EntitySystem
{
    [Dependency] private SharedMapSystem _maps = default!;
    [Dependency] private SharedEyeSystem _eye = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IGameTiming _time = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallDeviceComponent, InteractHandEvent>(UseDevice);
        SubscribeLocalEvent<DreamFallViewComponent, ComponentShutdown>(Cleanup);
    }

    private void UseDevice(EntityUid uid, DreamFallDeviceComponent device, InteractHandEvent args)
    {
        if (args.Handled)
            return;
        args.Handled = true;
        var user = args.User;
        var xform = Transform(uid);
        switch (device.Device)
        {
            case "navigator":
                if (xform.GridUid is not { } grid || !TryComp<MapGridComponent>(grid, out var map))
                    return;
                var tile = _maps.CoordinatesToTile(grid, map, xform.Coordinates);
                _popup.PopupEntity(Loc.GetString("dreamfall-position", ("x", tile.X), ("y", tile.Y)), uid, user);
                break;
            case "plough":
                if (!device.Active)
                {
                    device.Active = true;
                    SpawnAtPosition("DreamFallFarmSoil", xform.Coordinates);
                    QueueDel(uid);
                }
                break;
            case "flag":
                _popup.PopupEntity(MetaData(uid).EntityName, uid, user);
                break;
            case "hookah":
                if (device.NextUse > _time.CurTime)
                    return;
                device.NextUse = _time.CurTime + TimeSpan.FromSeconds(5);
                SpawnAtPosition("DreamFallExhaledSmoke", xform.Coordinates);
                break;
            case "wheel":
            case "gear":
                device.Active = !device.Active;
                _popup.PopupEntity(Loc.GetString(device.Active ? "dreamfall-running" : "dreamfall-stopped"), uid, user);
                break;
        }
    }

    public bool IsPowered(EntityUid station)
    {
        var transform = Transform(station);
        var grid = transform.GridUid;
        if (grid == null)
            return false;
        var query = EntityQueryEnumerator<DreamFallDeviceComponent, TransformComponent>();
        while (query.MoveNext(out _, out var gear, out var gx))
        {
            if (!gear.Active || gear.Device != "gear" || gx.GridUid != grid ||
                (gx.LocalPosition - transform.LocalPosition).LengthSquared() > 9)
                continue;
            var wheels = EntityQueryEnumerator<DreamFallDeviceComponent, TransformComponent>();
            while (wheels.MoveNext(out _, out var wheel, out var wx))
            {
                if (wheel.Active && wheel.Device == "wheel" && wx.GridUid == grid &&
                    (wx.LocalPosition - gx.LocalPosition).LengthSquared() <= 9)
                    return true;
            }
        }
        return false;
    }

    [SubscribeLocalEvent]
    private void Survey(DreamFallSurveyEvent args)
    {
        if (args.Handled || !TryComp<EyeComponent>(args.Performer, out var eye))
            return;
        var user = args.Performer;
        if (args.Mode == "return")
        {
            RemComp<DreamFallViewComponent>(user);
            args.Handled = true;
            return;
        }
        var viewing = TryComp<DreamFallViewComponent>(user, out var view);
        if (eye.Target is { } active && (!viewing || view!.Camera != active))
            return;
        if (viewing && TerminatingOrDeleted(view!.Camera))
        {
            RemComp<DreamFallViewComponent>(user);
            return;
        }
        var origin = Transform(viewing ? view!.Camera : user);
        if (origin.GridUid is not { } grid || !TryComp<MapGridComponent>(grid, out var source))
            return;
        var cell = _maps.CoordinatesToTile(grid, source, origin.Coordinates);
        if (args.Mode is "above" or "below")
        {
            if (!TryComp<DreamFallFloorComponent>(grid, out var floor) ||
                (args.Mode == "above" ? floor.Above : floor.Below) is not { } next)
                return;
            grid = next;
        }
        if (!TryComp<MapGridComponent>(grid, out var target) ||
            !_maps.TryGetTileRef(grid, target, cell, out var tile) || tile.Tile.IsEmpty)
            return;
        var coordinates = _maps.GridTileToLocal(grid, target, cell);
        var camera = SpawnAtPosition(args.Mode == "flood" ? "DreamFallDreamFloodEye" : "DreamFallDreamVisionEye", coordinates);
        var current = EnsureComp<DreamFallViewComponent>(user);
        var previous = current.Camera;
        current.Camera = camera;
        current.End = _time.CurTime + TimeSpan.FromSeconds(12);
        _eye.SetTarget(user, camera, eye);
        if (viewing && !TerminatingOrDeleted(previous))
            QueueDel(previous);
        args.Handled = true;
    }

    private void Cleanup(EntityUid uid, DreamFallViewComponent view, ComponentShutdown args)
    {
        if (TryComp<EyeComponent>(uid, out var eye) && eye.Target == view.Camera)
            _eye.SetTarget(uid, null, eye);
        if (!TerminatingOrDeleted(view.Camera))
            QueueDel(view.Camera);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var query = EntityQueryEnumerator<DreamFallViewComponent>();
        while (query.MoveNext(out var uid, out var view))
        {
            if (view.End <= _time.CurTime || TerminatingOrDeleted(view.Camera))
                RemCompDeferred<DreamFallViewComponent>(uid);
        }
    }
}
