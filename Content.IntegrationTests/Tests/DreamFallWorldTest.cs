using Content.Server._DreamFall.Combat;
using System.Linq;
using Content.Shared._DreamFall.Combat;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Prototypes;
using Content.Server._DreamFall.World;
using Content.Shared.Interaction;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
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
    [Test]
    public async Task AimAndTrainingFollowTheFighter()
    {
        var map = await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var actor = SSpawnAtPosition("MobDreamFallHuman", map.GridCoords);
            var jobs = SEntMan.System<AshfordSystem>();
            Assert.That(jobs.Train(actor, "DreamFallHunter"), Is.True);
            var fighter = SEntMan.GetComponent<DreamFallFighterComponent>(actor);
            var stance = SEntMan.GetComponent<DreamFallStanceComponent>(actor);
            Assert.That(stance.Archery, Is.GreaterThan(stance.Crossbows));
            var time = fighter.WorkTime("medicine");
            var combat = SEntMan.System<DreamFallCombatSystem>();
            foreach (var zone in new[] { StrikeZone.Head, StrikeZone.LeftArm, StrikeZone.RightLeg, StrikeZone.Torso })
            {
                combat.SelectZone(actor, zone);
                Assert.That(fighter.Aim, Is.EqualTo(zone));
                Assert.That(stance.Aim, Is.EqualTo(zone));
            }

            Assert.That(jobs.Train(actor, "DreamFallFeldsher"), Is.True);
            Assert.That(fighter.WorkTime("medicine"), Is.LessThan(time));
            Assert.That(fighter.Skills.ContainsKey("bows"), Is.False);
            Assert.That(fighter.TrainingReport().Length, Is.GreaterThan(2));
        });
    }

    [Test]
    public void HudScalesAndReticleCoversBothSides()
    {
        var small = Content.Client._DreamFall.Hud.VanderlinPanel.HudScale(720, 1280);
        var large = Content.Client._DreamFall.Hud.VanderlinPanel.HudScale(1440, 2560);
        Assert.That(large, Is.EqualTo(small * 2).Within(0.01f));
        Assert.That(Content.Client._DreamFall.Combat.AimDoll.Pick(32, 46), Is.EqualTo(StrikeZone.Head));
        Assert.That(Content.Client._DreamFall.Combat.AimDoll.Pick(32, 33), Is.EqualTo(StrikeZone.Torso));
        Assert.That(Content.Client._DreamFall.Combat.AimDoll.Pick(45, 29), Is.EqualTo(StrikeZone.LeftArm));
        Assert.That(Content.Client._DreamFall.Combat.AimDoll.Pick(19, 29), Is.EqualTo(StrikeZone.RightArm));
        Assert.That(Content.Client._DreamFall.Combat.AimDoll.Pick(39, 12), Is.EqualTo(StrikeZone.LeftLeg));
        Assert.That(Content.Client._DreamFall.Combat.AimDoll.Pick(25, 12), Is.EqualTo(StrikeZone.RightLeg));
        Assert.That(Content.Client._DreamFall.Combat.AimDoll.Pick(1, 1), Is.Null);
    }

    [TestCase("OakHuntingBow", "SteelArrow", "IronCrossbowBolt")]
    [TestCase("GuardCrossbow", "IronCrossbowBolt", "SteelArrow")]
    [TestCase("Slurbow", "IronLightBolt", "HeavySteelBolt")]
    [TestCase("AncientSiegebow", "HeavySteelBolt", "IronLightBolt")]
    public async Task ArcheryFeed(string weapon, string ammo, string incompatible)
    {
        var map = await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var slots = SEntMan.System<Content.Shared.Containers.ItemSlots.ItemSlotsSystem>();
            var gun = SSpawnAtPosition("DreamFallGear" + weapon, map.GridCoords);
            var wrong = SSpawnAtPosition("DreamFallGear" + incompatible, map.GridCoords);
            Assert.That(slots.TryInsert(gun, "projectiles", wrong, null), Is.False);
            for (var i = 0; i < 2; i++)
            {
                var shot = SSpawnAtPosition("DreamFallGear" + ammo, map.GridCoords);
                Assert.That(slots.TryInsert(gun, "projectiles", shot, null), Is.True);
                var ev = new Content.Shared.Weapons.Ranged.Events.TakeAmmoEvent(1, [], map.GridCoords, null);
                SEntMan.EventBus.RaiseLocalEvent(gun, ev);
                Assert.That(ev.Ammo.Single().Entity, Is.EqualTo(shot));
            }
        });
    }

    [Test]
    public async Task DrawAndShootCrossbow()
    {
        var map = await CreateTestMap();
        EntityUid user = default;
        EntityUid gun = default;
        await Server.WaitAssertion(() =>
        {
            user = SSpawnAtPosition("MobDreamFallHuman", map.GridCoords);
            gun = SSpawnAtPosition("DreamFallGearGuardCrossbow", map.GridCoords);
            var hands = SEntMan.System<Content.Shared.Hands.EntitySystems.SharedHandsSystem>();
            Assert.That(hands.TryPickupAnyHand(user, gun), Is.True);
            var bolt = SSpawnAtPosition("DreamFallGearIronCrossbowBolt", map.GridCoords);
            var slots = SEntMan.System<Content.Shared.Containers.ItemSlots.ItemSlotsSystem>();
            Assert.That(slots.TryInsert(gun, "projectiles", bolt, user), Is.True);
            var check = new AttemptShootEvent(user, null);
            SEntMan.EventBus.RaiseLocalEvent(gun, ref check);
            Assert.That(check.Cancelled, Is.True);
            var use = new Content.Shared.Interaction.Events.UseInHandEvent(user);
            SEntMan.EventBus.RaiseLocalEvent(gun, use);
            Assert.That(use.Handled, Is.True);
            Assert.That(SEntMan.GetComponent<DreamFallCrossbowComponent>(gun).Cocked, Is.False);
        });
        await RunTicksSync(260);
        await Server.WaitAssertion(() =>
        {
            var bow = SEntMan.GetComponent<DreamFallCrossbowComponent>(gun);
            Assert.That(bow.Cocked, Is.True);
            var gunSystem = SEntMan.System<SharedGunSystem>();
            var target = new Robust.Shared.Map.EntityCoordinates(map.GridCoords.EntityId,
                map.GridCoords.Position + new System.Numerics.Vector2(4, 0));
            Assert.That(gunSystem.AttemptShoot(user, (gun, SEntMan.GetComponent<GunComponent>(gun)), target), Is.True);
            Assert.That(bow.Cocked, Is.False);
        });
    }

    [TestCase("WoodenShield")]
    [TestCase("BucklerShield")]
    [TestCase("KiteShield")]
    public async Task ShieldProtectsAndTakesWear(string model)
    {
        var map = await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var user = SSpawnAtPosition("MobDreamFallHuman", map.GridCoords);
            var shield = SSpawnAtPosition("DreamFallGear" + model, map.GridCoords);
            var hands = SEntMan.System<Content.Shared.Hands.EntitySystems.SharedHandsSystem>();
            Assert.That(hands.TryPickupAnyHand(user, shield), Is.True);
            var block = SEntMan.GetComponent<Content.Shared.Blocking.Components.BlockingComponent>(shield);
            var system = SEntMan.System<Content.Shared.Blocking.BlockingSystem>();
            var damage = SEntMan.System<Content.Shared.Damage.Systems.DamageableSystem>();
            var hit = new Content.Shared.Damage.DamageSpecifier(
                Server.ProtoMan.Index<Content.Shared.Damage.Prototypes.DamageTypePrototype>("Slash"), 20);
            var passive = damage.ChangeDamage(user, hit).GetTotal();
            Assert.That(passive.Float(), Is.InRange(1f, 19.99f));
            Assert.That(system.RaiseShield((shield, block), user), Is.True);
            var active = damage.ChangeDamage(user, hit).GetTotal();
            Assert.That(active.Float(), Is.LessThan(passive.Float()));
            Assert.That(damage.GetTotalDamage(shield).Float(), Is.GreaterThan(20f));
            Assert.That(system.LowerShield((shield, block), user), Is.True);
        });
    }

    [Test]
    public async Task BandageConsumesOneDose()
    {
        var map = await CreateTestMap();
        EntityUid user = default;
        EntityUid roll = default;
        await Server.WaitAssertion(() =>
        {
            user = SSpawnAtPosition("MobDreamFallHuman", map.GridCoords);
            roll = SSpawnAtPosition("DreamFallGearBandageRollFull", map.GridCoords);
            var hands = SEntMan.System<Content.Shared.Hands.EntitySystems.SharedHandsSystem>();
            Assert.That(hands.TryPickupAnyHand(user, roll), Is.True);
            var hit = new Content.Shared.Damage.DamageSpecifier(
                Server.ProtoMan.Index<Content.Shared.Damage.Prototypes.DamageTypePrototype>("Slash"), 5);
            var wounds = SEntMan.System<Content.Shared.Damage.Systems.DamageableSystem>();
            wounds.ChangeDamage(user, hit);
            Assert.That(wounds.GetAllDamage(user).DamageDict["Slash"].Float(), Is.EqualTo(5f));
            var use = new Content.Shared.Interaction.Events.UseInHandEvent(user);
            SEntMan.EventBus.RaiseLocalEvent(roll, use);
            Assert.That(use.Handled, Is.True);
            Assert.That(SEntMan.System<Content.Shared.Stacks.SharedStackSystem>().GetCount(roll), Is.EqualTo(4));
        });
        await RunTicksSync(210);
        await Server.WaitAssertion(() =>
        {
            Assert.That(SEntMan.System<Content.Shared.Stacks.SharedStackSystem>().GetCount(roll), Is.EqualTo(3));
            var injuries = SEntMan.System<Content.Shared.Damage.Systems.DamageableSystem>().GetAllDamage(user);
            injuries.DamageDict.TryGetValue("Slash", out var cut);
            Assert.That(cut.Float(), Is.Zero);
        });
    }

    [TestCase("AppearanceDreamFallHuman")]
    [TestCase("AppearanceDreamFallElf")]
    [TestCase("AppearanceDreamFallMountainDwarf")]
    [TestCase("AppearanceDreamFallTiefling")]
    [TestCase("AppearanceDreamFallKobold")]
    [TestCase("AppearanceDreamFallRakshari")]
    public async Task TrousersStayUnderArmour(string appearance)
    {
        await Client.WaitAssertion(() =>
        {
            var actor = CSpawn(appearance);
            var inventory = CEntMan.System<Content.Shared.Inventory.InventorySystem>();
            var sprites = CEntMan.System<Robust.Client.GameObjects.SpriteSystem>();
            // Equip in reverse draw order to catch the missing-slot fallback.
            Assert.That(inventory.TryEquip(actor, CSpawn("DreamFallGearBlacksmithLeatherApron"), "cloak", silent: true, force: true), Is.True);
            Assert.That(inventory.TryEquip(actor, CSpawn("DreamFallGearIronBandedArmor"), "outerClothing", silent: true, force: true), Is.True);
            Assert.That(inventory.TryEquip(actor, CSpawn("DreamFallGearClothingUniformTravelTunic"), "jumpsuit", silent: true, force: true), Is.True);
            Assert.That(inventory.TryEquip(actor, CSpawn("DreamFallGearClothingPantsCloth"), "legs", silent: true, force: true), Is.True);
            Assert.That(sprites.LayerMapTryGet(actor, "legs-0", out var legs, false), Is.True);
            Assert.That(sprites.LayerMapTryGet(actor, "jumpsuit-0", out var shirt, false), Is.True);
            Assert.That(sprites.LayerMapTryGet(actor, "outerClothing-0", out var armour, false), Is.True);
            Assert.That(sprites.LayerMapTryGet(actor, "cloak-0", out var apron, false), Is.True);
            Assert.That(sprites.LayerMapTryGet(actor, HumanoidVisualLayers.Tail, out var tail, false), Is.True);
            Assert.That(sprites.LayerMapTryGet(actor, HumanoidVisualLayers.TailOverlay, out var tip, false), Is.True);
            Assert.That(sprites.LayerMapTryGet(actor, HumanoidVisualLayers.Chest, out var body, false), Is.True);
            Assert.That(tail, Is.LessThan(body));
            Assert.That(tip, Is.LessThan(body));
            Assert.That(armour, Is.LessThan(apron));
            Assert.That(legs, Is.LessThan(shirt));
            Assert.That(shirt, Is.LessThan(armour));
        });
    }

    [Test]
    public async Task ValidateDreamFallProfiles()
    {
        await Server.WaitAssertion(() =>
        {
            var departments = Server.ProtoMan.EnumeratePrototypes<Content.Shared.Roles.DepartmentPrototype>()
                .Where(d => d.IsDreamFall).ToArray();
            Assert.That(departments.Length, Is.EqualTo(11));
            var roles = departments.SelectMany(d => d.Roles).ToArray();
            Assert.That(roles.Length, Is.EqualTo(71));
            Assert.That(roles, Is.Unique);
            foreach (var department in departments)
            {
                var job = department.Roles.First();
                var profile = new HumanoidCharacterProfile().WithJobPriority(job, JobPriority.High);
                profile.EnsureValid(ServerSession!, Robust.Shared.IoC.IoCManager.Instance!);
                Assert.That(profile.JobPriorities.ContainsKey(job), Is.True, department.ID);
            }

            var legacy = new HumanoidCharacterProfile()
                .WithJobPriority("Passenger", JobPriority.High)
                .WithAntagPreference("Traitor", true);
            legacy.EnsureValid(ServerSession!, Robust.Shared.IoC.IoCManager.Instance!);
            Assert.That(legacy.AntagPreferences, Is.Empty);
            Assert.That(legacy.JobPriorities.Keys.Select(job => job.Id), Is.EquivalentTo(new[] { "DreamFallSettler" }));

            var merchant = legacy.WithTraitPreference("DreamFallSavings", Server.ProtoMan);
            merchant.EnsureValid(ServerSession!, Robust.Shared.IoC.IoCManager.Instance!);
            Assert.That(merchant.TraitPreferences.Any(t => t.Id == "DreamFallSavings"), Is.True);
            var rakshari = HumanoidCharacterAppearance.DefaultWithSpecies("DreamFallRakshari", Sex.Female);
            var elf = HumanoidCharacterAppearance.EnsureValid(rakshari, "DreamFallElf", Sex.Female);
            var model = merchant.WithSpecies("DreamFallElf").WithCharacterAppearance(elf)
                .WithJobPriority("DreamFallSmith", JobPriority.High);
            model.EnsureValid(ServerSession!, Robust.Shared.IoC.IoCManager.Instance!);
            var parts = model.Appearance.Markings.Values.SelectMany(v => v.Values)
                .SelectMany(v => v).Select(v => v.MarkingId.Id).ToArray();
            Assert.That(parts, Does.Contain("DreamFallVElfEars"));
            Assert.That(parts, Does.Not.Contain("DreamFallVCatEars"));

            var races = Server.ProtoMan.EnumeratePrototypes<SpeciesPrototype>()
                .Where(r => r.ID.StartsWith("DreamFall", System.StringComparison.Ordinal)).ToArray();
            Assert.That(races.Length, Is.EqualTo(21));
            foreach (var sex in new[] { Sex.Male, Sex.Female })
            {
                var total = 0;
                foreach (var race in races)
                {
                    var appearance = HumanoidCharacterAppearance.DefaultWithSpecies(race.ID, sex);
                    var checkedAppearance = HumanoidCharacterAppearance.EnsureValid(appearance, race.ID, sex);
                    var actual = checkedAppearance.Markings.Values.SelectMany(layers => layers.Values)
                        .SelectMany(group => group).Select(marking => marking.MarkingId.Id)
                        .Where(id => id.StartsWith("DreamFall", System.StringComparison.Ordinal)).ToArray();
                    var expected = Server.ProtoMan.Index<MarkingsGroupPrototype>(race.ID).Limits.Values
                        .SelectMany(limit => limit.Default).Select(marking => marking.Id)
                        .Where(id => id.StartsWith("DreamFall", System.StringComparison.Ordinal)).ToArray();
                    Assert.That(actual, Is.EquivalentTo(expected), $"{race.ID} {sex}");
                    total += actual.Length;
                }
                Assert.That(total, Is.EqualTo(15));
            }
        });
    }

    [Test]
    public async Task SpawnInventory()
    {
        var map = await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var inventory = Server.ProtoMan.EnumeratePrototypes<EntityPrototype>()
                .Where(p => p.ID.StartsWith("DreamFallGear", System.StringComparison.Ordinal) &&
                            p.ID != "DreamFallGearbox" && !p.Abstract)
                .ToArray();
            Assert.That(inventory.Length, Is.GreaterThanOrEqualTo(5495));
            foreach (var prototype in inventory)
            {
                var item = SSpawnAtPosition(prototype.ID, map.GridCoords);
                Assert.That(SEntMan.HasComponent<Content.Shared.Item.ItemComponent>(item), Is.True, prototype.ID);
                SDeleteNow(item);
            }
        });
    }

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

    [TestCase(false)]
    [TestCase(true)]
    public async Task LeapAcrossOpening(bool blocked)
    {
        EntityUid ground = default, upper = default, person = default;
        await Server.WaitAssertion(() =>
        {
            var map = Server.ProtoMan.Index<GameMapPrototype>("DreamFallAshford");
            ground = SEntMan.System<ServerGameTicker>().LoadGameMap(map, out _,
                DeserializationOptions.Default with { InitializeMaps = true }).Single();
            upper = SEntMan.GetComponent<DreamFallFloorComponent>(ground).Above!.Value;
            // The mine shaft borders the smithy's west wall. The loft opening has a clear far edge.
            person = SSpawnAtPosition("MobDreamFallHuman", blocked
                ? new Robust.Shared.Map.EntityCoordinates(ground, 3.5f, -4.5f)
                : new Robust.Shared.Map.EntityCoordinates(upper, -7.5f, 8.5f));
        });
        await RunTicksSync(6);
        await Server.WaitAssertion(() =>
        {
            SEntMan.System<SharedTransformSystem>().SetLocalRotation(person, Robust.Shared.Maths.Angle.FromDegrees(90));
            var actions = SEntMan.System<Content.Shared.Actions.SharedActionsSystem>();
            var jump = actions.GetActions(person).Single(a =>
                SEntMan.GetComponent<MetaDataComponent>(a.Owner).EntityPrototype?.ID == "DreamFallLeap");
            actions.PerformAction(person, jump);
            Assert.That(SEntMan.HasComponent<Content.Shared.Throwing.ThrownItemComponent>(person), Is.True);
        });
        await RunTicksSync(36);
        await Server.WaitAssertion(() =>
        {
            var floors = SEntMan.GetComponent<DreamFallFloorComponent>(ground);
            var position = Server.Transform(person);
            Assert.That(position.GridUid, Is.EqualTo(blocked ? floors.Below!.Value : upper), $"Position {position.LocalPosition}");
            if (!blocked)
                Assert.That(position.LocalPosition.X, Is.GreaterThanOrEqualTo(-6f));
            Assert.That(SEntMan.HasComponent<Content.Shared.Stunnable.KnockedDownComponent>(person), Is.EqualTo(blocked));
            foreach (var grid in new[] { floors.Above!.Value, floors.Below!.Value, ground })
                SDeleteNow(Server.Transform(grid).MapUid!.Value);
        });
    }

    [Test]
    public async Task SingleStairOnOpenUpperTile()
    {
        EntityUid lower = default, upper = default, walker = default, stair = default;
        await Server.WaitAssertion(() =>
        {
            var map = Server.ProtoMan.Index<GameMapPrototype>("DreamFallAshford");
            lower = SEntMan.System<ServerGameTicker>().LoadGameMap(map, out _,
                DeserializationOptions.Default with { InitializeMaps = true }).Single();
            upper = SEntMan.GetComponent<DreamFallFloorComponent>(lower).Above!.Value;
            stair = SSpawnAtPosition("DreamFallStairs", new Robust.Shared.Map.EntityCoordinates(lower, -1.5f, 4.5f));
            walker = SSpawnAtPosition("MobDreamFallHuman", new Robust.Shared.Map.EntityCoordinates(lower, -1.8f, 4.5f));
        });
        await RunTicksSync(6);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.Transform(walker).GridUid, Is.EqualTo(lower));
            SEntMan.System<SharedTransformSystem>().SetCoordinates(walker,
                new Robust.Shared.Map.EntityCoordinates(lower, -1.4f, 4.5f));
        });
        await RunTicksSync(8);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.Transform(walker).MapUid, Is.EqualTo(Server.Transform(upper).MapUid));
            SDeleteNow(stair);
        });
        await RunTicksSync(10);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.Transform(walker).GridUid, Is.EqualTo(lower));
            var mine = SEntMan.GetComponent<DreamFallFloorComponent>(lower).Below!.Value;
            foreach (var grid in new[] { upper, mine, lower })
                SDeleteNow(Server.Transform(grid).MapUid!.Value);
        });
    }

    [Test]
    public async Task TargetedTraumaDetachesOnlySelectedArm()
    {
        var map = await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var user = SSpawnAtPosition("MobDreamFallHuman", map.GridCoords);
            var victim = SSpawnAtPosition("MobDreamFallHuman", map.GridCoords);
            SEntMan.EnsureComponent<DreamFallFighterComponent>(user).Aim = StrikeZone.LeftArm;
            var hands = SEntMan.System<Content.Shared.Hands.EntitySystems.SharedHandsSystem>();
            Assert.That(hands.GetHandCount(victim), Is.EqualTo(2));
            var cut = new Content.Shared.Damage.DamageSpecifier(
                Server.ProtoMan.Index<Content.Shared.Damage.Prototypes.DamageTypePrototype>("Slash"), 26);
            var damage = SEntMan.System<Content.Shared.Damage.Systems.DamageableSystem>();
            damage.ChangeDamage(victim, cut, true, origin: user);
            var fighter = SEntMan.GetComponent<DreamFallFighterComponent>(victim);
            Assert.That(fighter.Wounds(StrikeZone.LeftArm), Is.Positive);
            Assert.That(hands.GetHandCount(victim), Is.EqualTo(2));
            damage.ChangeDamage(victim, cut, true, origin: user);
            Assert.That(fighter.Missing[(int)StrikeZone.LeftArm], Is.True);
            Assert.That(fighter.Missing[(int)StrikeZone.RightArm], Is.False);
            Assert.That(hands.GetHandCount(victim), Is.EqualTo(1));
            Assert.That(SEntMan.System<Content.Shared.Body.Systems.HealthSeveritySystem>().GetBleedPercent(victim), Is.Positive);
        });
    }

    [Test]
    public async Task TargetedSurgery()
    {
        EntityUid ground = default;
        Robust.Shared.Map.EntityCoordinates position = default;
        EntityUid user = default, target = default, tool = default;
        const StrikeZone zone = StrikeZone.RightArm;
        await Server.WaitAssertion(() =>
        {
            var map = Server.ProtoMan.Index<GameMapPrototype>("DreamFallAshford");
            ground = SEntMan.System<ServerGameTicker>().LoadGameMap(map, out _,
                DeserializationOptions.Default with { InitializeMaps = true }).Single();
            position = new Robust.Shared.Map.EntityCoordinates(ground, -2.5f, 0.5f);
            user = SSpawnAtPosition("MobDreamFallHuman", position);
            target = SSpawnAtPosition("MobDreamFallHuman", new Robust.Shared.Map.EntityCoordinates(ground, -1.5f, 0.5f));
            SEntMan.EnsureComponent<DreamFallFighterComponent>(user).Aim = zone;
            SEntMan.EnsureComponent<DreamFallFighterComponent>(target);
            SEntMan.System<Content.Shared.Stunnable.SharedStunSystem>().TryKnockdown(target,
                System.TimeSpan.FromSeconds(40), force: true);
        });
        await Server.WaitAssertion(() =>
        {
            var hands = SEntMan.System<Content.Shared.Hands.EntitySystems.SharedHandsSystem>();
            var scalpel = SSpawnAtPosition("DreamFallGearRusticSurgicalScalpel", position);
            Assert.That(hands.TryPickupAnyHand(user, scalpel), Is.True);
            Assert.That(SEntMan.System<DreamFallCombatSystem>().StartOperation(user, target, scalpel, zone), Is.True);
            Assert.That(hands.TryDrop(user, scalpel), Is.True);
        });
        await RunTicksSync(105);
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.GetComponent<DreamFallFighterComponent>(target).Surgery[(int)zone], Is.Zero));
        foreach (var (name, expected) in new[] { ("RusticSurgicalScalpel", 1), ("RusticHemostat", 2),
                     ("RusticSurgicalRetractor", 3), ("HealingNeedle", 0) })
        {
            await Server.WaitAssertion(() =>
            {
                var hands = SEntMan.System<Content.Shared.Hands.EntitySystems.SharedHandsSystem>();
                tool = SSpawnAtPosition("DreamFallGear" + name, position);
                Assert.That(hands.TryPickupAnyHand(user, tool), Is.True);
                var medicine = SEntMan.System<DreamFallCombatSystem>();
                Assert.That(medicine.StartOperation(user, target, tool, StrikeZone.LeftArm), Is.False);
                Assert.That(medicine.StartOperation(user, target, tool, zone), Is.True, name);
            });
            await RunTicksSync(105);
            await Server.WaitAssertion(() =>
            {
                var patient = SEntMan.GetComponent<DreamFallFighterComponent>(target);
                Assert.That(patient.Surgery[(int)zone], Is.EqualTo(expected), name);
                Assert.That(patient.Surgery[(int)StrikeZone.LeftArm], Is.Zero);
                SDeleteNow(tool);
            });
        }
        await Server.WaitAssertion(() =>
        {
            var floors = SEntMan.GetComponent<DreamFallFloorComponent>(ground);
            foreach (var grid in new[] { floors.Above!.Value, floors.Below!.Value, ground })
                SDeleteNow(Server.Transform(grid).MapUid!.Value);
        });
    }

    [Test]
    public async Task AshfordWalkAndFall()
    {
        EntityUid ground = default, upper = default, person = default, ghost = default;
        await Server.WaitAssertion(() =>
        {
            var map = Server.ProtoMan.Index<GameMapPrototype>("DreamFallAshford");
            var ticker = SEntMan.System<ServerGameTicker>();
            ground = ticker.LoadGameMap(map, out _, DeserializationOptions.Default with { InitializeMaps = true }).Single();
            upper = SEntMan.GetComponent<DreamFallFloorComponent>(ground).Above!.Value;
            foreach (var landing in SEntMan.EntityQuery<DreamFallLandingComponent>())
                Assert.That(SEntMan.HasComponent<Content.Shared.Teleportation.Components.PortalComponent>(landing.Owner), Is.False);
            ghost = SSpawnAtPosition("MobObserver", new Robust.Shared.Map.EntityCoordinates(upper, -6.5f, 9.5f));
            person = SSpawnAtPosition("MobDreamFallHuman", new Robust.Shared.Map.EntityCoordinates(ground, -2.8f, 2.5f));
        });
        await RunTicksSync(8);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.Transform(person).GridUid, Is.EqualTo(ground));
            Assert.That(SEntMan.System<Content.Shared.Inventory.InventorySystem>().TryGetSlots(person, out var slots), Is.True);
            Assert.That(slots!.Select(slot => slot.Name), Is.EquivalentTo(new[]
            {
                "mask", "head", "mouth", "back", "cloak", "backLeft", "neck", "outerClothing",
                "wrists", "ring", "jumpsuit", "gloves", "pocket1", "belt", "pocket2", "legs", "shoes",
            }));
            var actions = SEntMan.System<Content.Shared.Actions.SharedActionsSystem>().GetActions(person)
                .Select(action => SEntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID).ToArray();
            Assert.That(actions, Does.Contain("ActionToggleEyes"));
            Assert.That(actions, Does.Contain("DreamFallLeap"));
            var ability = SEntMan.System<Content.Shared.Actions.SharedActionsSystem>();
            var eyes = ability.GetActions(person).Single(action =>
                SEntMan.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID == "ActionToggleEyes");
            var vision = SEntMan.GetComponent<Content.Shared.Eye.Blinding.Components.BlindableComponent>(person);
            Assert.That(vision.IsBlind, Is.False);
            ability.PerformAction(person, eyes);
            Assert.That(vision.IsBlind, Is.True);
            ability.PerformAction(person, eyes);
            Assert.That(vision.IsBlind, Is.False);
            Assert.That(SEntMan.GetComponent<Content.Shared._DreamFall.Levels.DreamFallStairMotionComponent>(person).Lift, Is.Positive);
            SEntMan.System<SharedTransformSystem>().SetCoordinates(person,
                new Robust.Shared.Map.EntityCoordinates(ground, -2.5f, 2.5f));
        });
        await RunTicksSync(15);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.Transform(ghost).MapUid, Is.EqualTo(Server.Transform(upper).MapUid));
            var levels = SEntMan.System<DreamFallFloorSystem>();
            Assert.That(levels.MoveGhost(ghost, true), Is.False);
            Assert.That(levels.MoveGhost(ghost, false), Is.True);
            Assert.That(Server.Transform(ghost).MapUid, Is.EqualTo(Server.Transform(ground).MapUid));
            SEntMan.System<SharedTransformSystem>().SetCoordinates(ghost,
                new Robust.Shared.Map.EntityCoordinates(ground, -2.5f, 2.5f));
            Assert.That(Server.Transform(person).GridUid, Is.EqualTo(upper));
            Assert.That(Server.Transform(person).LocalPosition.X, Is.EqualTo(-2.5f).Within(0.05f));
            var map = Server.Transform(upper).MapUid!.Value;
            SEntMan.System<SharedTransformSystem>().SetCoordinates(person, new Robust.Shared.Map.EntityCoordinates(map, -1.35f, 4.45f));
        });
        await RunTicksSync(12);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.Transform(person).GridUid, Is.EqualTo(ground));
            Assert.That(Server.Transform(person).LocalPosition.X, Is.EqualTo(-1.35f).Within(0.05f));
            Assert.That(SEntMan.HasComponent<Content.Shared.Stunnable.KnockedDownComponent>(person), Is.True);
            Assert.That(SEntMan.HasComponent<Content.Shared._DreamFall.Levels.DreamFallStairMotionComponent>(person), Is.False);
            var levels = SEntMan.System<DreamFallFloorSystem>();
            Assert.That(Server.Transform(ghost).MapUid, Is.EqualTo(Server.Transform(ground).MapUid));
            Assert.That(levels.MoveGhost(ghost, true), Is.True);
            Assert.That(Server.Transform(ghost).MapUid, Is.EqualTo(Server.Transform(upper).MapUid));
            Assert.That(levels.MoveGhost(person, true), Is.False);
            Assert.That(levels.CanLookUp(person, out var view), Is.True);
            Assert.That(view.EntityId, Is.EqualTo(upper));
            SEntMan.System<SharedTransformSystem>().SetCoordinates(person,
                new Robust.Shared.Map.EntityCoordinates(ground, -9.5f, 6.5f));
            Assert.That(levels.CanLookUp(person, out _), Is.False);
            var bottom = SEntMan.GetComponent<DreamFallFloorComponent>(ground).Below!.Value;
            foreach (var grid in new[] { upper, bottom, ground })
                SDeleteNow(Server.Transform(grid).MapUid!.Value);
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
                Assert.That(atmos.IsSimulatedGrid(level), Is.False);
                var air = atmos.GetTileMixture(level, Server.Transform(level).MapUid, new Robust.Shared.Maths.Vector2i(x, y));
                Assert.That(air, Is.Not.Null);
                Assert.That(air.Immutable, Is.True);
                Assert.That(air.Pressure, Is.InRange(95f, 110f));
                Assert.That(air.GetMoles(Gas.Oxygen), Is.GreaterThan(19f));
            }
            var station = SEntMan.System<ServerStationSystem>().GetOwningStation(grid);
            Assert.That(station, Is.Not.Null);
            var spawner = SEntMan.System<StationSpawningSystem>();
            foreach (var role in Server.ProtoMan.EnumeratePrototypes<Content.Shared.Roles.JobPrototype>()
                         .Select(job => job.ID).Where(id => id.StartsWith("DreamFall", System.StringComparison.Ordinal)))
            {
                var mob = spawner.SpawnPlayerCharacterOnStation(station, role, new HumanoidCharacterProfile());
                Assert.That(mob, Is.Not.Null, role);
                Assert.That(Server.Transform(mob.Value).GridUid, Is.EqualTo(grid), role);
            }

            var species = Server.ProtoMan.EnumeratePrototypes<SpeciesPrototype>().Where(s => s.RoundStart).ToArray();
            Assert.That(species.Select(s => s.ID), Is.EquivalentTo(new[]
            {
                "DreamFallHuman", "DreamFallHollowKin", "DreamFallMountainDwarf", "DreamFallJarositeDwarf",
                "DreamFallDwarfOrc", "DreamFallElf", "DreamFallDarkElf", "DreamFallSnowElf",
                "DreamFallHalfling", "DreamFallHarpy", "DreamFallKobold", "DreamFallFormikrag",
                "DreamFallAasimar", "DreamFallHalfDrow", "DreamFallHalfElf", "DreamFallHalfOrc",
                "DreamFallHalfSnowElf", "DreamFallTiefling", "DreamFallRakshari", "DreamFallTriton", "DreamFallMedicator",
            }));
            foreach (var race in species)
            {
                Assert.That(race.ID, Does.StartWith("DreamFall"));
                var resident = spawner.SpawnPlayerCharacterOnStation(station, "DreamFallSettler",
                    new HumanoidCharacterProfile().WithSpecies(race.ID));
                Assert.That(resident, Is.Not.Null, race.ID);
                SDeleteNow(resident.Value);
            }

            var traveler = spawner.SpawnPlayerCharacterOnStation(station, "DreamFallSettler", new HumanoidCharacterProfile())!.Value;
            var landings = SEntMan.EntityQuery<DreamFallLandingComponent>().ToArray();
            Assert.That(landings.Length, Is.EqualTo(8));
            foreach (var entry in landings.Where(l => Server.Transform(l.Owner).GridUid == grid))
            {
                var go = new InteractHandEvent(traveler, entry.Owner);
                SEntMan.EventBus.RaiseLocalEvent(entry.Owner, go);
                Assert.That(go.Handled, Is.False);
                Assert.That(Server.Transform(traveler).GridUid, Is.EqualTo(grid));
                Assert.That(entry.Target == floors.Above || entry.Target == floors.Below, Is.True);
                Assert.That(landings.Any(l => Server.Transform(l.Owner).GridUid == entry.Target &&
                    l.Target == grid && Server.Transform(l.Owner).LocalPosition == Server.Transform(entry.Owner).LocalPosition), Is.True);
            }

            SDeleteNow(Server.Transform(floors.Above.Value).MapUid.Value);
            SDeleteNow(Server.Transform(floors.Below.Value).MapUid.Value);
            SDeleteNow(Server.Transform(grid).MapUid.Value);
            if (SEntMan.EntityExists(station.Value))
                SDeleteNow(station.Value);
        });
    }

    [Test]
    public async Task AlloyAndValidateAnvilPlans()
    {
        var map = await CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            foreach (var recipe in DreamFallAnvilSystem.Plans)
            {
                Assert.That(Server.ProtoMan.HasIndex<EntityPrototype>(recipe.Input), Is.True, recipe.Input);
                Assert.That(Server.ProtoMan.HasIndex<EntityPrototype>(recipe.Product), Is.True, recipe.Product);
                Assert.That(recipe.Count, Is.Positive);
            }
            var furnace = SSpawnAtPosition("DreamFallSmithingForge", map.GridCoords);
            var actor = SSpawnAtPosition("MobDreamFallHuman", map.GridCoords);
            SEntMan.System<AshfordSystem>().Train(actor, "DreamFallBlacksmith");
            var hands = SEntMan.System<Content.Shared.Hands.EntitySystems.SharedHandsSystem>();
            var forge = SEntMan.System<DreamFallForgeSystem>();
            var copper = SSpawnAtPosition("DreamFallGearCopperIngot", map.GridCoords);
            var tin = SSpawnAtPosition("DreamFallGearTinIngot", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(actor, copper), Is.True);
            Assert.That(hands.TryPickupAnyHand(actor, tin), Is.True);
            Assert.That(forge.Alloy(furnace, actor, copper, tin), Is.EqualTo("dreamfall-forge-cold"));
            var coal = SSpawnAtPosition("DreamFallGearCoalChunk", map.GridCoords);
            Assert.That(forge.Process(furnace, coal, out _, actor), Is.EqualTo("dreamfall-forge-lit"));
            Assert.That(forge.Alloy(furnace, actor, copper, tin), Is.EqualTo("df-forge-ingot"));
            Assert.That(forge.Alloy(furnace, actor, copper, tin), Is.EqualTo("dreamfall-forge-help"));
            Assert.That(SEntMan.GetComponent<DreamFallForgeComponent>(furnace).Heat, Is.EqualTo(2));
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
