using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._DreamFall.Crafting;
using Content.Server._DreamFall.Levels;
using Content.Server.GameTicking;
using Content.Server.Station.Systems;
using Content.Shared.Maps;
using Content.Shared.Storage.EntitySystems;
using Content.Shared.Atmos;
using Content.Shared.Light.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Preferences;
using Content.Shared.Station.Systems;
using Content.Shared.Weapons.Melee;
using Robust.Shared.EntitySerialization;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests;

public sealed class DreamFallWorldTest : GameTest
{
    [TestCase("DreamFallWoodenStorageChest")]
    [TestCase("DreamFallWoodenStorageCloset")]
    public async Task StoreAndReleaseItem(string prototype)
    {
        var map = await CreateTestMap();
        var box = await SpawnAtPosition(prototype, map.GridCoords);
        var key = await SpawnAtPosition("DreamFallKeyArmory", map.GridCoords);
        await Server.WaitAssertion(() =>
        {
            var storage = SEntMan.System<SharedEntityStorageSystem>();
            storage.CloseStorage(box);
            Assert.That(storage.Insert(key, box), Is.True);
            Assert.That(Server.Transform(key).ParentUid, Is.EqualTo(box));
            storage.OpenStorage(box);
            Assert.That(Server.Transform(key).ParentUid, Is.Not.EqualTo(box));
        });
    }

    [Test]
    public async Task LoadAshfordAndSpawnResidents()
    {
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.ProtoMan.TryIndex<GameMapPrototype>("DreamFallAshford", out var map), Is.True);
            var ticker = SEntMan.System<ServerGameTicker>();
            var grid = ticker.LoadGameMap(map, out _, DeserializationOptions.Default with { InitializeMaps = true }).Single();
            var floors = SEntMan.GetComponent<DreamFallFloorComponent>(grid);
            Assert.That(floors.Above, Is.Not.Null);
            Assert.That(floors.Below, Is.Not.Null);
            var atmos = SEntMan.System<AtmosphereSystem>();
            foreach (var (level, x, y) in new[] { (grid, -1, -1), (grid, -9, 8), (floors.Above.Value, -9, 6), (floors.Below.Value, 8, -7) })
            {
                Assert.That(SEntMan.HasComponent<ImplicitRoofComponent>(level), Is.False);
                var air = atmos.GetTileMixture(level, Server.Transform(level).MapUid, new Robust.Shared.Maths.Vector2i(x, y));
                Assert.That(air, Is.Not.Null);
                Assert.That(air.Pressure, Is.InRange(95f, 110f));
                Assert.That(air.GetMoles(Gas.Oxygen), Is.GreaterThan(19f));
            }
            var station = SEntMan.System<ServerStationSystem>().GetOwningStation(grid);
            Assert.That(station, Is.Not.Null);
            var spawner = SEntMan.System<StationSpawningSystem>();
            foreach (var role in new[] { "DreamFallSettler", "DreamFallSmith", "DreamFallHealer", "DreamFallWarden" })
            {
                var mob = spawner.SpawnPlayerCharacterOnStation(station, role, new HumanoidCharacterProfile());
                Assert.That(mob, Is.Not.Null, role);
                Assert.That(Server.Transform(mob.Value).GridUid, Is.EqualTo(grid), role);
            }

            SDeleteNow(Server.Transform(floors.Above.Value).MapUid.Value);
            SDeleteNow(Server.Transform(floors.Below.Value).MapUid.Value);
            SDeleteNow(Server.Transform(grid).MapUid.Value);
            if (SEntMan.EntityExists(station.Value))
                SDeleteNow(station.Value);
        });
    }

    [Test]
    public async Task SmeltAndForge()
    {
        var map = await CreateTestMap();
        var furnace = await SpawnAtPosition("DreamFallSmithingForge", map.GridCoords);
        var coal = await SpawnAtPosition("Coal1", map.GridCoords);
        var spare = await SpawnAtPosition("Coal1", map.GridCoords);
        var ore = await SpawnAtPosition("SteelOre1", map.GridCoords);
        await Server.WaitAssertion(() =>
        {
            var forge = SEntMan.System<DreamFallForgeSystem>();
            Assert.That(forge.Process(furnace, ore, out _), Is.EqualTo("dreamfall-forge-cold"));
            Assert.That(forge.Process(furnace, coal, out _), Is.EqualTo("dreamfall-forge-lit"));
            Assert.That(forge.Process(furnace, spare, out _), Is.EqualTo("dreamfall-forge-hot"));
            Assert.That(forge.Process(furnace, ore, out var steel), Is.EqualTo("dreamfall-forge-steel"));
            Assert.That(forge.Process(furnace, steel.Value, out var blade), Is.EqualTo("dreamfall-forge-blade"));
            Assert.That(SEntMan.HasComponent<DreamFallParryComponent>(blade), Is.True);
            Assert.That(SEntMan.GetComponent<DreamFallForgeComponent>(furnace).Heat, Is.Zero);
            Assert.That(forge.Process(furnace, spare, out _), Is.EqualTo("dreamfall-forge-lit"));
        });
    }
}
