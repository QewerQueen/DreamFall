using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server._DreamFall.Levels;
using Content.Server._DreamFall.Combat;
using Content.Server._DreamFall.Mapping;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;
using Content.Shared._DreamFall.Levels;
using Content.Shared.Gravity;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests;

public sealed class DreamFallFloorTest : GameTest
{
    [SidedDependency(Side.Server)] private DreamFallFloorSystem _floors = default!;
    [SidedDependency(Side.Server)] private AtmosphereSystem _atmos = default!;
    [SidedDependency(Side.Server)] private SharedAppearanceSystem _appearance = default!;

    [Test]
    public async Task PracticeRooms()
    {
        var demo = SEntMan.System<DreamFallDemoSystem>();
        EntityUid top = default;
        EntityUid bottom = default;
        await Server.WaitAssertion(() =>
        {
            (top, bottom) = demo.GetOrCreate();
            Assert.That(demo.GetOrCreate(), Is.EqualTo((top, bottom)));
            Assert.That(Server.Transform(top).MapID, Is.Not.EqualTo(Server.Transform(bottom).MapID));
        });
        var faller = await SpawnAtPosition("MobHuman", new EntityCoordinates(top, 3.5f, 0.5f));
        var walker = await SpawnAtPosition("MobHuman", new EntityCoordinates(top, -2.5f, 0.5f));
        await RunTicksSync(12);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.Transform(faller).GridUid, Is.EqualTo(bottom));
            Assert.That(Server.Transform(walker).GridUid, Is.EqualTo(bottom));
            Assert.That(SEntMan.GetComponent<DreamFallFighterComponent>(faller).LegImpact, Is.EqualTo(12f));
            Assert.That(SEntMan.HasComponent<DreamFallFighterComponent>(walker), Is.False);
            SDeleteNow(Server.Transform(top).MapUid!.Value);
            SDeleteNow(Server.Transform(bottom).MapUid!.Value);
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task VerticalDrop(bool throughMiddle)
    {
        var low = await CreateTestMap();
        var middle = await CreateTestMap();
        var high = await CreateTestMap();
        var center = new Vector2(0.5f);
        var hole = await SpawnAtPosition("DreamFallOpening", high.GridCoords.Offset(center));
        if (throughMiddle)
            await SpawnAtPosition("DreamFallOpening", middle.GridCoords.Offset(center));

        var depth = throughMiddle ? 2 : 1;
        var target = throughMiddle ? low : middle;
        await Server.WaitAssertion(() =>
        {
            foreach (var map in new[] { high, middle, low })
            {
                var moles = new float[Atmospherics.AdjustedNumberOfGases];
                moles[(int)Gas.Oxygen] = 21.824779f;
                moles[(int)Gas.Nitrogen] = 82.10312f;
                _atmos.SetMapAtmosphere(map.MapUid, false, new GasMixture(moles, Atmospherics.T20C));
            }
            var gravity = SEntMan.EnsureComponent<GravityComponent>(high.Grid.Owner);
            gravity.Enabled = gravity.Inherent = true;
            Assert.That(_floors.ResolveLanding(hole, out _, out _, out _), Is.False);
            Assert.That(_floors.Link(high.Grid.Owner, middle.Grid.Owner), Is.True);
            Assert.That(_floors.Link(high.Grid.Owner, low.Grid.Owner), Is.False);
            Assert.That(_floors.Link(middle.Grid.Owner, low.Grid.Owner), Is.True);
            Assert.That(_floors.Link(low.Grid.Owner, high.Grid.Owner), Is.False);
            Assert.That(_floors.ResolveLanding(hole, out var position, out _, out var height), Is.True);
            Assert.That(height, Is.EqualTo(depth));
            Assert.That(position.EntityId, Is.EqualTo(target.Grid.Owner));
        });

        var walker = await SpawnAtPosition("MobHuman", high.GridCoords.Offset(center));
        await RunTicksSync(12);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.Transform(walker).MapID, Is.EqualTo(target.MapId));
            var injury = SEntMan.GetComponent<DreamFallFighterComponent>(walker);
            Assert.That(injury.LegImpact, Is.EqualTo(12f * depth));
            Assert.That(injury.Fracture, Is.EqualTo(throughMiddle));
            Assert.That(_appearance.TryGetData<int>(hole, DreamFallView.Depth, out var seen), Is.True);
            Assert.That(seen, Is.EqualTo(depth));
            SDeleteNow(middle.MapUid);
            Assert.That(_floors.ResolveLanding(hole, out _, out _, out _), Is.False);
            SDeleteNow(low.MapUid);
        });
    }
}
