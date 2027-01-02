using Content.Shared._DreamFall.Combat;
using Content.Shared.Movement.Systems;
using Content.Server._DreamFall.Combat;
using Content.Server._DreamFall.Levels;
using Content.Server.Atmos.EntitySystems;
using Content.Server.GameTicking;
using Content.Shared.Atmos;
using Content.Shared.Interaction;
using Content.Shared.GameTicking;
using Content.Shared.Gravity;
using Content.Shared.Atmos.Components;
using Content.Shared.Light.Components;
using Content.Shared._DreamFall.Levels;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._DreamFall.World;

[RegisterComponent]
public sealed partial class DreamFallAirComponent : Component { }

[RegisterComponent]
public sealed partial class DreamFallLandingComponent : Component
{
    public EntityUid Target;
}

/// <summary>Builds the village on the grid that owns the job and late-join markers.</summary>
public sealed partial class AshfordSystem : EntitySystem
{
    [Dependency] private SharedMapSystem _maps = default!;
    [Dependency] private ITileDefinitionManager _tiles = default!;
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private DreamFallFloorSystem _floors = default!;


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

    public bool Train(EntityUid uid, string job)
    {
        if (!AshfordTraining.Roles.TryGetValue(job, out var training))
            return false;

        var fighter = EnsureComp<DreamFallFighterComponent>(uid);
        fighter.Strength = training.Strength;
        fighter.Endurance = training.Endurance;
        fighter.Practice = training.Practice;
        fighter.Perception = training.Perception;
        fighter.Intelligence = training.Intelligence;
        fighter.Constitution = training.Constitution;
        fighter.Speed = training.Speed;
        fighter.Fortune = training.Fortune;
        fighter.Skills = new(training.Skills);
        var stance = EnsureComp<DreamFallStanceComponent>(uid);
        stance.Archery = fighter.Accuracy("bows");
        stance.Crossbows = fighter.Accuracy("crossbows");
        Dirty(uid, stance);
        EntityManager.System<MovementSpeedModifierSystem>().RefreshMovementSpeedModifiers(uid);
        return true;
    }

    private void OnSpawn(PlayerSpawnCompleteEvent ev)
    {
        if (ev.JobId is { } job && Train(ev.Mob, job))
            return;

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
            var seed = unchecked((uint)(x * 73856093 ^ y * 19349663));
            var floor = building
                ? (x < 0 && y > 0 ? "DreamFallParquet" : x > 0 && y < 0 ? "DreamFallStone" : "DreamFallBoards")
                : road ? (seed % 7 == 0 ? "DreamFallMoss" : seed % 3 == 0 ? "DreamFallPavers" : "DreamFallStone")
                : Math.Abs(x) == 2 || Math.Abs(y) == 2 ? "DreamFallSoil" : "DreamFallGrass";
            var variant = floor is "DreamFallGrass" or "DreamFallSoil" ? (byte)((seed >> 7) % 4) : (byte)0;
            cells.Add((new Vector2i(x, y), new Tile(_tiles[floor].TileId, variant: variant)));
        }
        _maps.SetTiles(village, cells);
        Border(village, -18, -14, 18, 14, "DreamFallWallNaturalRock");
        House(village, -9, 7, "DreamFallWallRoughWood");
        House(village, 9, 7, "DreamFallWallRoughBrick");
        House(village, -9, -7, "DreamFallWallRoughBrick");
        House(village, 9, -7, "DreamFallWallRoughWood");

        for (var x = -16; x <= 16; x += 4)
        {
            Place(village, "DreamFallPineTree", x, 13);
            Place(village, "DreamFallBedraggledForestTree", x, -13);
        }
        foreach (var side in new[] { -16, 16 })
        {
            for (var y = -10; y <= 10; y += 4)
                Place(village, "DreamFallBedraggledForestTree", side, y);
        }

        foreach (var side in new[] { -1, 1 })
        {
            Place(village, "DreamFallWoodenLanternPost", side * 4, 2);
            Place(village, "DreamFallWoodenLanternPost", side * 4, -2);
        }
        Place(village, "DreamFallWallLogFireplace", 2, 2);
        Place(village, "DreamFallWallLogFireplace", -12, 5);
        Place(village, "MaterialWoodPlank1", -11, 5);
        Place(village, "DreamFallMillstone", -9, 10);
        Place(village, "DreamFallBakersTrough", -8, 10);
        Place(village, "WheatBushel", -10, 10);
        Place(village, "DreamFallWorkingGrandfatherClock", -6, 5);
        Place(village, "DreamFallTownNoticeBoard", -3, -2);
        Place(village, "DreamFallStrawPracticeDummy", -11, -5);
        Place(village, "DreamFallLoom", 6, 5);
        Place(village, "CottonBol", 7, 5);
        Place(village, "DreamFallAnvil", 11, -7);
        Place(village, "FoodDough", -10, 5);
        Place(village, "FoodMeat", -9, 5);
        Place(village, "FoodPotato", -8, 5);
        Place(village, "KitchenKnife", -7, 5);
        for (var y = 5; y <= 9; y++)
            Place(village, "DreamFallFarmSoil", 3, y);
        Place(village, "PotatoSeeds", 2, 5);
        Place(village, "CarrotSeeds", 2, 6);
        Place(village, "TomatoSeeds", 2, 7);
        Place(village, "WheatSeeds", 2, 8);
        Place(village, "Bucket", 2, 9);
        Place(village, "DreamFallWell", 2, 10);
        Place(village, "DreamFallWildPumpkinPatch", -4, 8);
        Place(village, "DreamFallForageBush", -4, 9);
        Place(village, "DreamFallGobletTavernSign", -10, 3);
        Place(village, "DreamFallBlacksmithWorkshopSign", 8, -3);
        Place(village, "DreamFallPeddler", -11, 2);
        Place(village, "DreamFallCopperface", -10, 2);
        Place(village, "DreamFallJawbank", -7, 2);
        Place(village, "DreamFallHermesMail", -6, 2);
        Place(village, "Paper", -5, 2);
        Place(village, "DreamFallCoveMailTube", 6, -2);
        Place(village, "DreamFallNavigator", 3, -2);
        Place(village, "DreamFallPylonBed", 15, 5);
        Place(village, "DreamFallDreamSeedStrength", 14, 5);
        Place(village, "DreamFallGreaterDreamTalisman", -9, 9);
        Place(village, "DreamFallWaterwheel", -14, 2);
        Place(village, "DreamFallGearbox", -12, 2);
        Place(village, "DreamFallStoneGrindingWheel", -12, 1);
        Place(village, "DreamFallStockpile", 7, -2);
        Place(village, "DreamFallSmithySilverface", 11, -2);
        Place(village, "DreamFallMeister", 12, -2);
        Place(village, "DreamFallGoldface", 13, -2);
        Place(village, "DreamFallWildsRitualCircle", 15, 7);
        Place(village, "DreamFallSunRitualCircle", 15, 9);
        Place(village, "FoodEgg", 15, 6);
        for (var x = -15; x <= -13; x++)
        for (var y = -2; y <= 2; y++)
            Place(village, "DreamFallPondWater", x, y);
        Place(village, "DreamFallRusticWoodenBench", -2, 3);
        Place(village, "DreamFallRusticWoodenBench", 2, -2);
        Place(village, "MobChicken", -3, 6);
        Place(village, "MobGoat", -3, -7);
        Place(village, "MobCow", 3, -9);
        foreach (var x in new[] { -11, -8 })
        {
            Place(village, "DreamFallRusticTableWood", x, 7);
            Place(village, "DreamFallRusticWoodenChair", x, 8);
            Place(village, "DreamFallRusticWoodenChair", x, 6);
            Place(village, "FoodBreadPlain", x, 7);
            Place(village, "DrinkAleGlass", x, 7);
            Place(village, "DrinkWaterCup", x, 7);
        }
        Place(village, "FoodCheese", -8, 7);
        Place(village, "FoodMeatCooked", -11, 7);
        Place(village, "DreamFallInnBed", 6, 9);
        Place(village, "DreamFallInnBed", 8, 9);
        Place(village, "DreamFallInnBed", 10, 9);
        Place(village, "DreamFallRusticTableWood", 11, 6);
        Place(village, "Gauze", 11, 6);
        Place(village, "Brutepack", 11, 6);
        Place(village, "DreamFallWoodenStorageCloset", 12, 9);
        Place(village, "DreamFallWoodenDrawerCabinet", -6, 9);
        Place(village, "DreamFallWoodenStorageChest", 6, -9);
        for (var x = -12; x <= -6; x++)
            Place(village, x == -9 ? "DreamFallMedievalDoorBarsArmory" : "DreamFallWallStoneBrick", x, -7);
        Place(village, "DreamFallKeyArmory", -8, -5);
        Place(village, "DreamFallWoodenStorageChest", -8, -9);
        foreach (var x in new[] { -14, -4, 4, 14 })
        {
            Place(village, "DreamFallYellowFlowerBush", x, 6);
            Place(village, "DreamFallPurpleFlowerBush", x, -6);
            Place(village, "DreamFallGrassyBush", x, 10);
        }
        Place(village, "DreamFallRusticTableWood", -11, -8);
        Place(village, "DreamFallParryingDagger", -11, -8);
        Place(village, "WoodenBuckler", -11, -8);
        Place(village, "Spear", -10, -8);
        Place(village, "DreamFallGearOakHuntingBow", -11, -7);
        Place(village, "DreamFallGearFilledArrowQuiver", -10, -7);
        Place(village, "DreamFallGearGuardCrossbow", -11, -6);
        Place(village, "DreamFallGearFilledBoltPouch", -10, -6);
        Place(village, "DreamFallInnBed", -7, -9);
        Place(village, "DreamFallSmithingForge", 10, -7);
        Place(village, "Pickaxe", 9, -7);
        Place(village, "DreamFallGearIronOreChunk", 9, -8);
        Place(village, "DreamFallGearSmithingHammer", 11, -8);
        Place(village, "Coal1", 10, -8);
        Place(village, "Torch", 7, -7);

        Fill(loft, -13, 3, -5, 11, "DreamFallBoards");
        Border(loft, -13, 3, -5, 11, "DreamFallWallRoughWood", -5, 4);
        Place(loft, "DreamFallInnBed", -10, 5);
        Place(loft, "DreamFallInnBed", -8, 5);
        _maps.SetTile(loft, new Vector2i(-7, 9), Tile.Empty);
        _maps.SetTile(loft, new Vector2i(-7, 8), Tile.Empty);

        Fill(mine, 1, -12, 15, -2, "DreamFallMine");
        Border(mine, 1, -12, 15, -2, "DreamFallWallNaturalRock", 2, -2);
        for (var x = 3; x <= 13; x++)
        {
            Place(mine, "DreamFallWallIronOre", x, -11);
            Place(mine, "DreamFallWallCoalOre", x, -3);
        }
        // A crosscut separates the two boulders from the main tunnel.
        for (var y = -10; y <= -4; y++)
        {
            if (y != -7)
                Place(mine, "DreamFallWallNaturalRock", 6, y);
        }
        var gate = Place(mine, "DreamFallMedievalDoorBars", 6, -7);
        foreach (var x in new[] { 5, 7 })
        {
            var lever = Place(mine, "DreamFallFloorLever", x, -6);
            Comp<DreamFallLeverComponent>(lever).Gate = gate;
        }
        Place(mine, "DreamFallGearTunnelPickaxe", 10, -9);
        Place(mine, "DreamFallWallCopperOre", 2, -10);
        Place(mine, "DreamFallWallTinOre", 2, -9);
        Place(mine, "DreamFallWallSilverOre", 14, -10);
        Place(mine, "DreamFallWallGoldOre", 14, -9);
        Place(mine, "DreamFallCoalBoulder", 4, -5);
        Place(mine, "DreamFallIronOreBoulder", 4, -9);
        if (!_floors.Link(loft, village) || !_floors.Link(village, mine))
            throw new InvalidOperationException("Ashford floor links are invalid.");
        _floors.EnablePlane(loft, village.Owner);
        _floors.EnablePlane(village, mine.Owner);
        _floors.EnablePlane(mine, null);
        Stairs(village, loft, -12, 9);
        Stairs(village, mine, 12, -9);
        // Direct access to both levels from the main road.
        Fill(loft, -4, 3, -2, 5, "DreamFallBoards");
        Fill(loft, -3, 2, -2, 2, "DreamFallBoards");
        Fill(mine, 2, -1, 3, -1, "DreamFallMine");
        // The balcony overlooks the road. The square also opens onto the mineshaft.
        // Open edge, without a trigger or an invisible floor.
        _maps.SetTile(loft, new Vector2i(-2, 4), Tile.Empty);
        _maps.SetTile(loft, new Vector2i(-2, 5), Tile.Empty);
        _maps.SetTile(village, new Vector2i(4, -5), Tile.Empty);
        Stairs(village, loft, -3, 2);
        Stairs(village, mine, 2, -1);
        foreach (var grid in new[] { village, loft, mine })
            _atmos.SetAtmosphereSimulation((grid.Owner, EnsureComp<GridAtmosphereComponent>(grid.Owner)), false);
        return (loft.Owner, mine.Owner);
    }

    private void Prepare(Entity<MapGridComponent> grid, string light)
    {
        EnsureComp<RoofComponent>(grid.Owner);
        RemComp<ImplicitRoofComponent>(grid.Owner);
        var xform = Transform(grid.Owner);
        _maps.SetAmbientLight(xform.MapID, Color.FromHex(light));
        var moles = new float[Atmospherics.AdjustedNumberOfGases];
        moles[(int)Gas.Oxygen] = 21.824779f;
        moles[(int)Gas.Nitrogen] = 82.10312f;
        EnsureComp<DreamFallAirComponent>(xform.MapUid!.Value);
        _atmos.SetMapAtmosphere(xform.MapUid!.Value, false, new GasMixture(moles, Atmospherics.T20C));
        var gravity = EnsureComp<GravityComponent>(grid.Owner);
        gravity.Enabled = gravity.Inherent = true;
        Dirty(grid.Owner, gravity);
    }

    private void Fill(Entity<MapGridComponent> grid, int left, int bottom, int right, int top, string tile)
    {
        var cells = new List<(Vector2i, Tile)>();
        var id = _tiles[tile].TileId;
        for (var x = left; x <= right; x++)
        for (var y = bottom; y <= top; y++)
            cells.Add((new Vector2i(x, y), new Tile(id, variant: tile == "DreamFallMine" ? (byte)((x * 7 + y * 3) & 3) : (byte)0)));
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
                Place(grid, x == doorX && y == doorY ? new EntProtoId("DreamFallMedievalDoorWood") : wall, x, y);
        }
    }

    private EntityUid Place(Entity<MapGridComponent> grid, EntProtoId prototype, int x, int y) =>
        SpawnAtPosition(prototype, _maps.GridTileToLocal(grid.Owner, grid.Comp, new Vector2i(x, y)));

    private void Stairs(Entity<MapGridComponent> first, Entity<MapGridComponent> second, int x, int y)
    {
        var top = Place(first, "DreamFallWalkStair", x, y);
        var bottom = Place(second, "DreamFallWalkStair", x, y);
        EnsureComp<DreamFallLandingComponent>(top).Target = second.Owner;
        EnsureComp<DreamFallLandingComponent>(bottom).Target = first.Owner;
    }
}
