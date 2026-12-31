using System.Numerics;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Shared.Teleportation.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Physics.Systems;
using Content.Shared.Teleportation.Components;

namespace Content.IntegrationTests.Tests;

public sealed class DreamFallStairsTest : GameTest
{
    [SidedDependency(Side.Server)] private LinkedEntitySystem _links = default!;
    [SidedDependency(Side.Server)] private SharedTransformSystem _transform = default!;
    [SidedDependency(Side.Server)] private SharedMapSystem _maps = default!;
    [SidedDependency(Side.Server)] private SharedPhysicsSystem _physics = default!;

    [Test]
    public async Task ReturnAfterSteppingOff()
    {
        var lower = await CreateTestMap();
        var upper = await CreateTestMap();
        var start = lower.GridCoords.Offset(new Vector2(0.5f, 0.5f));
        var end = upper.GridCoords.Offset(new Vector2(0.5f, 0.5f));
        var aside = end.Offset(Vector2.UnitX);
        await Server.WaitPost(() => _maps.SetTile(upper.Grid, aside, upper.Tile.Tile));
        var first = await SpawnAtPosition("DreamFallStairs", start);
        var second = await SpawnAtPosition("DreamFallStairs", end);
        await Server.WaitAssertion(() => Assert.That(_links.TryLink(first, second), Is.True));
        var walker = await SpawnAtPosition("MobHuman", start);
        await RunTicksSync(10);
        Assert.That(Server.Transform(walker).MapID, Is.EqualTo(upper.MapId));

        await Server.WaitPost(() =>
        {
            _physics.WakeBody(walker);
            _transform.SetCoordinates(walker, aside);
        });
        await RunTicksSync(5);
        Assert.That(SEntMan.HasComponent<PortalTimeoutComponent>(walker), Is.False, "Landing still blocked after exit");
        await Server.WaitPost(() =>
        {
            _physics.WakeBody(walker);
            _transform.SetCoordinates(walker, end);
        });
        await RunTicksSync(10);
        Assert.That(Server.Transform(walker).MapID, Is.EqualTo(lower.MapId));

        await Server.WaitPost(() => SDeleteNow(second));
        await Server.WaitAssertion(() => Assert.That(_links.GetLink(first, out _), Is.False));
        await Server.WaitPost(() => SDeleteNow(lower.MapUid));
    }
}
