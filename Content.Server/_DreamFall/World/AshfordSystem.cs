using Content.Server._DreamFall.Combat;
using Content.Server._DreamFall.Levels;
using Content.Server.Atmos.EntitySystems;
using Content.Server.GameTicking;
using Content.Shared.Atmos;
using Content.Shared.GameTicking;
using Content.Shared.Gravity;
using Content.Shared.Teleportation.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._DreamFall.World;

/// <summary>Builds the village on the grid that owns the job and late-join markers.</summary>
public sealed partial class AshfordSystem : EntitySystem
{
    [Dependency] private SharedMapSystem _maps = default!;
    [Dependency] private ITileDefinitionManager _tiles = default!;
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private DreamFallFloorSystem _floors = default!;
    [Dependency] private LinkedEntitySystem _links = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PostGameMapLoad>(OnLoad);
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnSpawn);
    }

    private void OnLoad(PostGameMapLoad ev)
    {
        if (ev.GameMap.ID != "DreamFallAshford")
            return;
        var grid = ev.Grids[0];
        Build((grid, Comp<MapGridComponent>(grid)));
    }

    private void OnSpawn(PlayerSpawnCompleteEvent ev)
    {
        switch (ev.JobId)
        {
            case "DreamFallSettler":
                EnsureComp<DreamFallFighterComponent>(ev.Mob);
                break;
            case "DreamFallWarden":
                var guard = EnsureComp<DreamFallFighterComponent>(ev.Mob);
                guard.Practice = 10;
                guard.Endurance = 13;
                break;
            case "DreamFallSmith":
                EnsureComp<DreamFallFighterComponent>(ev.Mob).Strength = 14;
                break;
            case "DreamFallHealer":
                EnsureComp<DreamFallFighterComponent>(ev.Mob).Endurance = 12;
                break;
        }
    }

    public (EntityUid Loft, EntityUid Mine) Build(Entity<MapGridComponent> village)
    {
        Prepare(village, "#FFF1D2");
        var loft = _maps.CreateGridEntity(_maps.CreateMap());
        var mine = _maps.CreateGridEntity(_maps.CreateMap());
        Prepare(loft, "#EBC895");
        Prepare(mine, "#958893");

        // Local tile coordinates line up vertically. The loft is above the inn.
        var cells = new List<(Vector2i, Tile)>();
        for (var x = -18; x <= 18; x++)
        for (var y = -14; y <= 14; y++)
        {
            var building = Math.Abs(x) is >= 5 and <= 13 && Math.Abs(y) is >= 3 and <= 11;
            var road = Math.Abs(x) <= 1 || Math.Abs(y) <= 1 ||
                Math.Abs(x) == 9 && Math.Abs(y) == 2;
            var floor = building ? "FloorWood" : road ? "FloorDirt" : "FloorGrass";
            cells.Add((new Vector2i(x, y), new Tile(_tiles[floor].TileId)));
        }
        _maps.SetTiles(village, cells);
        Border(village, -18, -14, 18, 14, "WallRock");
        House(village, -9, 7, "WallWood");
        House(village, 9, 7, "WallBrick");
        House(village, -9, -7, "WallBrick");
        House(village, 9, -7, "WallWood");

        for (var x = -16; x <= 16; x += 4)
        {
            Place(village, "FloraTreeConifer", x, 13);
            Place(village, "FloraTree", x, -13);
        }
        foreach (var side in new[] { -16, 16 })
        {
            for (var y = -10; y <= 10; y += 4)
                Place(village, "FloraTree", side, y);
        }

        Place(village, "DreamFallHearth", 2, 2);
        Place(village, "DreamFallHearth", -12, 5);
        Place(village, "MaterialWoodPlank1", -11, 5);
        Place(village, "FoodDough", -10, 5);
        Place(village, "FoodMeat", -9, 5);
        Place(village, "FoodPotato", -8, 5);
        Place(village, "KitchenKnife", -7, 5);
        for (var y = 5; y <= 9; y++)
            Place(village, "HydroponicsSoil", 3, y);
        Place(village, "PotatoSeeds", 2, 5);
        Place(village, "CarrotSeeds", 2, 6);
        Place(village, "TomatoSeeds", 2, 7);
        Place(village, "WheatSeeds", 2, 8);
        Place(village, "Bucket", 2, 9);
        Place(village, "WaterTankFull", 2, 10);
        Place(village, "WoodenBench", -2, 2);
        Place(village, "WoodenBench", 2, -2);
        Place(village, "MobChicken", -3, 6);
        Place(village, "MobGoat", -3, -7);
        Place(village, "MobCow", 3, -9);
        foreach (var x in new[] { -11, -8 })
        {
            Place(village, "TableWood", x, 7);
            Place(village, "ChairWood", x, 8);
            Place(village, "ChairWood", x, 6);
            Place(village, "FoodBreadPlain", x, 7);
            Place(village, "DrinkAleGlass", x, 7);
            Place(village, "DrinkWaterCup", x, 7);
        }
        Place(village, "FoodCheese", -8, 7);
        Place(village, "FoodMeatCooked", -11, 7);
        Place(village, "Bed", 6, 9);
        Place(village, "Bed", 8, 9);
        Place(village, "Bed", 10, 9);
        Place(village, "TableWood", 11, 6);
        Place(village, "Gauze", 11, 6);
        Place(village, "Brutepack", 11, 6);
        Place(village, "TableWood", -11, -8);
        Place(village, "DreamFallParryingDagger", -11, -8);
        Place(village, "WoodenBuckler", -11, -8);
        Place(village, "Spear", -10, -8);
        Place(village, "Bed", -7, -9);
        Place(village, "DreamFallForge", 10, -7);
        Place(village, "Pickaxe", 9, -7);
        Place(village, "SteelOre1", 9, -8);
        Place(village, "Coal1", 10, -8);
        Place(village, "Torch", 7, -7);

        Fill(loft, -13, 3, -5, 11, "FloorWoodTile");
        Border(loft, -13, 3, -5, 11, "WallWood");
        Place(loft, "Bed", -10, 5);
        Place(loft, "Bed", -8, 5);
        Place(loft, "DreamFallOpening", -7, 9);
        Place(loft, "DreamFallOpening", -7, 8);

        Fill(mine, 1, -12, 15, -2, "FloorDirt");
        Border(mine, 1, -12, 15, -2, "WallRock");
        for (var x = 3; x <= 13; x++)
        {
            Place(mine, "IronRockIron", x, -11);
            Place(mine, "IronRockCoal", x, -3);
        }
        Place(mine, "Pickaxe", 10, -9);
        if (!_floors.Link(loft, village) || !_floors.Link(village, mine))
            throw new InvalidOperationException("Ashford floor links are invalid.");
        Stairs(village, loft, -12, 9);
        Stairs(village, mine, 12, -9);
        return (loft.Owner, mine.Owner);
    }

    private void Prepare(Entity<MapGridComponent> grid, string light)
    {
        var xform = Transform(grid.Owner);
        _maps.SetAmbientLight(xform.MapID, Color.FromHex(light));
        var moles = new float[Atmospherics.AdjustedNumberOfGases];
        moles[(int)Gas.Oxygen] = 21.824779f;
        moles[(int)Gas.Nitrogen] = 82.10312f;
        _atmos.SetMapAtmosphere(xform.MapUid!.Value, false, new GasMixture(moles, Atmospherics.T20C));
        var gravity = EnsureComp<GravityComponent>(grid.Owner);
        gravity.Enabled = gravity.Inherent = true;
        Dirty(grid.Owner, gravity);
    }

    private void Fill(Entity<MapGridComponent> grid, int left, int bottom, int right, int top, string tile)
    {
        var cells = new List<(Vector2i, Tile)>();
        var floor = new Tile(_tiles[tile].TileId);
        for (var x = left; x <= right; x++)
        for (var y = bottom; y <= top; y++)
            cells.Add((new Vector2i(x, y), floor));
        _maps.SetTiles(grid, cells);
    }

    private void House(Entity<MapGridComponent> grid, int x, int y, EntProtoId wall) =>
        Border(grid, x - 4, y - 4, x + 4, y + 4, wall, x, y > 0 ? y - 4 : y + 4);

    private void Border(Entity<MapGridComponent> grid, int left, int bottom, int right, int top,
        EntProtoId wall, int? doorX = null, int? doorY = null)
    {
        for (var x = left; x <= right; x++)
        for (var y = bottom; y <= top; y++)
        {
            if (x == left || x == right || y == bottom || y == top)
                Place(grid, x == doorX && y == doorY ? new EntProtoId("WoodDoor") : wall, x, y);
        }
    }

    private EntityUid Place(Entity<MapGridComponent> grid, EntProtoId prototype, int x, int y) =>
        SpawnAtPosition(prototype, _maps.GridTileToLocal(grid.Owner, grid.Comp, new Vector2i(x, y)));

    private void Stairs(Entity<MapGridComponent> first, Entity<MapGridComponent> second, int x, int y)
    {
        if (!_links.TryLink(Place(first, "DreamFallStairs", x, y), Place(second, "DreamFallStairs", x, y)))
            throw new InvalidOperationException("Ashford stair link failed.");
    }
}
