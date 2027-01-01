using System.Numerics;
using Content.Shared._DreamFall.Levels;
using Content.Shared.Maps;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Graphics;
using Robust.Shared.Utility;

namespace Content.Client._DreamFall.Levels;

public sealed partial class DreamFallOpeningVisualizer : VisualizerSystem<DreamFallOpeningComponent>
{
    [Dependency] private ITileDefinitionManager _tiles = default!;

    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private IClyde _clyde = default!;
    private readonly Dictionary<EntityUid, NetEntity> _targets = new();
    private readonly Dictionary<EntityUid, IClydeViewport> _windows = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallOpeningComponent, ComponentShutdown>((uid, _, _) => Close(uid));
    }

    private void Close(EntityUid opening)
    {
        _targets.Remove(opening);
        if (_windows.Remove(opening, out var window))
            window.Dispose();
    }

    public override void Shutdown()
    {
        foreach (var window in _windows.Values)
            window.Dispose();
        _windows.Clear();
        _targets.Clear();
        base.Shutdown();
    }

    // Render a tile of the lower map with its own lighting before the main viewport.
    [Dependency] private SharedMapSystem _maps = default!;
    private readonly Robust.Shared.Graphics.Eye _lowerEye = new() { DrawFov = false };

    public void RenderPlanes(IClydeViewport viewport, IEye main)
    {
        var origin = main.Position;
        RenderBelow(origin.MapId);
        if (!TryComp<DreamFallPlaneComponent>(_maps.GetMapOrInvalid(origin.MapId), out var plane) ||
            !TryComp<MapGridComponent>(plane.Grid, out var grid) ||
            !TryComp<TransformComponent>(plane.LowerGrid, out var lower) ||
            lower.MapID == MapId.Nullspace || lower.MapID == origin.MapId)
        {
            viewport.Render();
            return;
        }

        var center = new Vector2i((int)MathF.Floor(origin.X), (int)MathF.Floor(origin.Y));
        var exposed = false;
        for (var y = -10; y <= 10 && !exposed; y++)
        for (var x = -12; x <= 12; x++)
        {
            var cell = center + new Vector2i(x, y);
            if ((!_maps.TryGetTileRef(plane.Grid, grid, cell, out var tile) || tile.Tile.IsEmpty)
                && TryComp<MapGridComponent>(plane.LowerGrid, out var bottom)
                && _maps.TryGetTileRef(plane.LowerGrid.Value, bottom, cell, out var under) && !under.Tile.IsEmpty)
            {
                exposed = true;
                break;
            }
        }

        if (!exposed)
        {
            viewport.Render();
            return;
        }

        var clear = viewport.ClearColor;
        try
        {
            _lowerEye.Position = new MapCoordinates(origin.Position, lower.MapID);
            _lowerEye.Rotation = main.Rotation;
            _lowerEye.Scale = main.Scale;
            _lowerEye.Offset = main.Offset;
            _lowerEye.DrawLight = main.DrawLight;
            viewport.Eye = _lowerEye;
            viewport.ClearColor = Color.Black;
            viewport.Render();
            viewport.Eye = main;
            viewport.ClearColor = null;
            viewport.Render();
        }
        finally
        {
            viewport.Eye = main;
            viewport.ClearColor = clear;
        }
    }

    private void RenderBelow(Robust.Shared.Map.MapId currentMap)
    {
        foreach (var (uid, target) in _targets)
        {
            if (!TryComp<SpriteComponent>(uid, out var sprite) || Transform(uid).MapID != currentMap ||
                !TryGetEntity(target, out var camera) || TerminatingOrDeleted(camera.Value))
                continue;
            var position = _transform.GetMapCoordinates(camera.Value);
            if (position.MapId == currentMap || position.MapId == Robust.Shared.Map.MapId.Nullspace)
                continue;
            if (!_windows.TryGetValue(uid, out var window))
            {
                window = _clyde.CreateViewport(new Vector2i(32, 32), new TextureSampleParameters { Filter = false });
                window.Eye = new Robust.Shared.Graphics.Eye { Zoom = Vector2.One, DrawFov = false };
                _windows.Add(uid, window);
            }
            ((Robust.Shared.Graphics.Eye)window.Eye!).Position = position;
            window.Render();
            SpriteSystem.LayerSetTexture((uid, sprite), 0, window.RenderTarget.Texture);
        }
    }

    protected override void OnAppearanceChange(EntityUid uid, DreamFallOpeningComponent component,
        ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        if (args.TryGetData<NetEntity>(DreamFallView.Viewpoint, out var view) && view != NetEntity.Invalid)
            _targets[uid] = view;
        else
            Close(uid);

        if (!args.TryGetData<int>(DreamFallView.Depth, out var depth) || depth <= 0 ||
            !args.TryGetData<ushort>(DreamFallView.Floor, out var id) ||
            _tiles[id] is not ContentTileDefinition { Sprite: { } path })
        {
            Close(uid);
            SpriteSystem.LayerSetColor((uid, args.Sprite), 0, Color.Black);
            return;
        }

        args.TryGetData<byte>(DreamFallView.Variant, out var variant);
        var texture = SpriteSystem.Frame0(new SpriteSpecifier.Texture(path));
        if (texture.Width > 32 && texture.Height >= 32)
        {
            var x = 32 * Math.Min((int)variant, texture.Width / 32 - 1);
            texture = new AtlasTexture(texture, UIBox2.FromDimensions(new Vector2(x, 0), new Vector2(32)));
        }
        var light = MathF.Max(0.18f, 0.66f - 0.12f * depth);
        SpriteSystem.LayerSetTexture((uid, args.Sprite), 0, texture);
        SpriteSystem.LayerSetColor((uid, args.Sprite), 0, new Color(light, light, light + 0.06f));
    }
}
