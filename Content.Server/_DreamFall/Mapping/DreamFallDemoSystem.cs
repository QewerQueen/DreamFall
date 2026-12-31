using Content.Server._DreamFall.Levels;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;
using Content.Shared.Gravity;
using Content.Shared.Teleportation.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._DreamFall.Mapping;

/// <summary>Two isolated rooms for local vertical movement and combat tests.</summary>
public sealed partial class DreamFallDemoSystem : EntitySystem
{
    [Dependency] private SharedMapSystem _maps = default!;
    [Dependency] private ITileDefinitionManager _tiles = default!;
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private DreamFallFloorSystem _floors = default!;
    [Dependency] private LinkedEntitySystem _links = default!;

    private EntityUid? _loft;
    private EntityUid? _hall;

    public (EntityUid Loft, EntityUid Hall) GetOrCreate()
    {
        if (_loft is { } loft && _hall is { } hall && !TerminatingOrDeleted(loft) && !TerminatingOrDeleted(hall))
            return (loft, hall);

        var top = Room("FloorWood", "WallWood", Color.FromHex("#FFE1BD"));
        var bottom = Room("FloorGrass", "WallBrick", Color.FromHex("#C0CDE3"));
        if (!_floors.Link(top, bottom) ||
            !_links.TryLink(Spawn("DreamFallStairs", Cell(top, -3, 0)), Spawn("DreamFallStairs", Cell(bottom, -3, 0))))
        {
            QueueDel(Transform(top).MapUid);
            QueueDel(Transform(bottom).MapUid);
            throw new InvalidOperationException("Could not connect DreamFall demo rooms.");
        }

        Spawn("DreamFallOpening", Cell(top, 3, 0));
        Spawn("DreamFallOpening", Cell(top, 3, 1));
        Spawn("DreamFallParryingDagger", Cell(top, -1, 0));
        Spawn("DreamFallParryingDagger", Cell(top, 1, 0));
        Spawn("TableWood", Cell(top, 0, 2));
        Spawn("ChairWood", Cell(top, -1, 2));
        Spawn("ChairWood", Cell(top, 1, 2));
        Spawn("Bed", Cell(bottom, -3, 2));
        Spawn("Gauze", Cell(bottom, 0, 1));
        Spawn("Brutepack", Cell(bottom, 1, 1));
        _loft = top.Owner;
        _hall = bottom.Owner;
        return (top.Owner, bottom.Owner);
    }

    private EntityCoordinates Cell(Entity<MapGridComponent> grid, int x, int y) =>
        _maps.GridTileToLocal(grid.Owner, grid.Comp, new Vector2i(x, y));

    private Entity<MapGridComponent> Room(string floor, EntProtoId wall, Color light)
    {
        var map = _maps.CreateMap(out var id);
        _maps.SetAmbientLight(id, light);
        var moles = new float[Atmospherics.AdjustedNumberOfGases];
        moles[(int)Gas.Oxygen] = 21.824779f;
        moles[(int)Gas.Nitrogen] = 82.10312f;
        _atmos.SetMapAtmosphere(map, false, new GasMixture(moles, Atmospherics.T20C));
        var grid = _maps.CreateGridEntity(id);
        var gravity = EnsureComp<GravityComponent>(grid.Owner);
        gravity.Enabled = gravity.Inherent = true;
        Dirty(grid.Owner, gravity);
        var tile = new Tile(_tiles[floor].TileId);
        var cells = new List<(Vector2i, Tile)>();
        for (var x = -5; x <= 5; x++)
        for (var y = -4; y <= 4; y++)
            cells.Add((new Vector2i(x, y), tile));
        _maps.SetTiles(grid, cells);
        foreach (var (position, _) in cells)
        {
            if (Math.Abs(position.X) == 5 || Math.Abs(position.Y) == 4)
                Spawn(wall, Cell(grid, position.X, position.Y));
        }
        return grid;
    }
}
