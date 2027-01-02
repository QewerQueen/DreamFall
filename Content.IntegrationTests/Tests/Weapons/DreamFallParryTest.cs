using System.Numerics;
using Content.Client._DreamFall.Combat;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using Robust.Shared.Maths;
using Robust.UnitTesting;
using Content.Shared._DreamFall.Crafting;
using Content.Shared._DreamFall.Combat;
using System.Linq;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server._DreamFall.Combat;
using Content.Server._DreamFall.Crafting;
using Content.Server._DreamFall.World;
using Content.Shared.Verbs;
using Content.Shared.Doors.Systems;
using Content.Shared.CombatMode;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Weapons.Melee;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Weapons;

public sealed class DreamFallParryTest : InteractionTest
{
    protected override string PlayerPrototype => "MobHuman";

    [Test]
    public async Task DollClickUpdatesServerAndClient()
    {
        AimDoll doll = null!;
        await Client.WaitAssertion(() =>
        {
            doll = new AimDoll { SetSize = new Vector2(192) };
            doll.Measure(new Vector2(192));
            doll.Arrange(UIBox2.FromDimensions(Vector2.Zero, new Vector2(192)));
            Assert.That(doll.Width, Is.EqualTo(192));
        });

        foreach (var (point, zone) in new[]
        {
            (new Vector2(96, 54), StrikeZone.Head),
            (new Vector2(135, 105), StrikeZone.LeftArm),
            (new Vector2(75, 156), StrikeZone.RightLeg),
        })
        {
            foreach (var state in new[] { BoundKeyState.Down, BoundKeyState.Up })
            {
                var click = new GUIBoundKeyEventArgs(EngineKeyFunctions.UIClick, state, default, true, point, point);
                await Client.DoGuiEvent(doll, click);
                await RunTicks(2);
            }
            await RunTicks(8);
            await Server.WaitAssertion(() =>
                Assert.That(SEntMan.GetComponent<DreamFallFighterComponent>(SPlayer).Aim, Is.EqualTo(zone)));
            await Client.WaitAssertion(() =>
                Assert.That(CEntMan.GetComponent<DreamFallStanceComponent>(CPlayer).Aim, Is.EqualTo(zone)));
        }
    }

    [Test]
    public async Task LookThroughOpening()
    {
        await AddAtmosphere();
        Robust.Shared.GameObjects.EntityUid lowMap = default;
        Robust.Shared.GameObjects.EntityUid lowGrid = default;
        var hole = await SpawnAtPosition("DreamFallOpening",
            MapData.GridCoords.Offset(new System.Numerics.Vector2(1.5f, 0.5f)));
        await Server.WaitAssertion(() =>
        {
            lowMap = MapSystem.CreateMap(out var id);
            var grid = MapSystem.CreateGridEntity(id);
            lowGrid = grid.Owner;
            MapSystem.SetTile(grid, new Robust.Shared.Map.EntityCoordinates(lowGrid, 1.5f, 0.5f),
                new Robust.Shared.Map.Tile(TileMan[Plating].TileId));
            var floors = SEntMan.System<Content.Server._DreamFall.Levels.DreamFallFloorSystem>();
            Assert.That(floors.Link(MapData.Grid.Owner, lowGrid), Is.True);
            Assert.That(floors.ResolveLanding(hole, out _, out _, out _), Is.True);
        });
        await RunTicks(35);
        await Server.WaitAssertion(() =>
        {
            Assert.That(ServerSession!.ViewSubscriptions.Any(id => Server.Transform(id).GridUid == lowGrid), Is.True);
            Assert.That(Server.Transform(SPlayer).GridUid, Is.EqualTo(MapData.Grid.Owner));
            SDeleteNow(hole);
        });
        await RunTicks(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(ServerSession!.ViewSubscriptions.Any(id => Server.Transform(id).GridUid == lowGrid), Is.False);
            SDeleteNow(lowMap);
        });
    }

    [SidedDependency(Side.Server)] private SharedCombatModeSystem _combat = default!;
    [SidedDependency(Side.Server)] private SharedMeleeWeaponSystem _melee = default!;
    [SidedDependency(Side.Server)] private DamageableSystem _damage = default!;
    [SidedDependency(Side.Server)] private SharedVerbSystem _verbs = default!;

    [TestCase("DreamFallKeyArmory", true)]
    [TestCase("DreamFallKeyChurch", false)]
    [TestCase("DreamFallSkeletonKey", true)]
    public async Task DoorOnlyAcceptsMatchingKey(string key, bool allowed)
    {
        await AddAtmosphere();
        var door = ToServer(await SpawnTarget("DreamFallMedievalDoorBarsArmory"));
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.System<SharedDoorSystem>().CanOpen(door, user: SPlayer), Is.False));
        await PlaceInHands(key);
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.System<SharedDoorSystem>().CanOpen(door, user: SPlayer), Is.EqualTo(allowed)));
    }

    [Test]
    public async Task DeliverToSecondMailbox()
    {
        await AddAtmosphere();
        var from = ToServer(await SpawnTarget("DreamFallHermesMail"));
        Robust.Shared.Map.EntityCoordinates coordinates = default;
        await Server.WaitAssertion(() =>
            coordinates = Server.Transform(from).Coordinates.Offset(new System.Numerics.Vector2(0, 1)));
        await SetTile(Plating, SEntMan.GetNetCoordinates(coordinates), MapData.Grid);
        var dest = await SpawnAtPosition("DreamFallCoveMailTube", coordinates);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.Transform(from).GridUid, Is.Not.Null);
            Assert.That(Server.Transform(dest).GridUid, Is.EqualTo(Server.Transform(from).GridUid));
        });
        // PlaceInHands resolves the Paper stack to SheetPaper1 before checking entity prototypes.
        var note = await SpawnAtPosition("Paper", SEntMan.GetCoordinates(PlayerCoords));
        await Pickup(SEntMan.GetNetEntity(note));
        await Interact(awaitDoAfters: true);
        await Server.WaitAssertion(() =>
            Assert.That(Server.Transform(note).Coordinates, Is.EqualTo(Server.Transform(dest).Coordinates)));
    }

    [Test]
    public async Task PylonConsumesOneCharge()
    {
        await AddAtmosphere();
        var pylon = ToServer(await SpawnTarget("DreamFallPaintedDreamPylon"));
        await Interact(awaitDoAfters: true);
        Assert.That(SEntMan.GetComponent<DreamFallShrineComponent>(pylon).Charges, Is.EqualTo(7));
    }

    [Test]
    public async Task DepositAndWithdrawCoin()
    {
        await AddAtmosphere();
        var box = ToServer(await SpawnTarget("DreamFallJawbank"));
        await InteractUsing("DreamFallCopper");
        var vault = SEntMan.GetComponent<DreamFallVaultComponent>(box);
        Assert.That(vault.Coins.Count, Is.EqualTo(1));
        await Interact(awaitDoAfters: true);
        Assert.That(vault.Coins.Count, Is.Zero);
        await FindEntity(("DreamFallCopper", 1));
    }

    [TestCase("DreamFallPeddler", "FoodPumpkin", "DreamFallCopper")]
    [TestCase("DreamFallCopperface", "DreamFallCopper", "FoodCheese")]
    [TestCase("DreamFallSunRitualCircle", "Coal1", "Torch")]
    [TestCase("DreamFallMillstone", "WheatBushel", "DreamFallFlour")]
    [TestCase("DreamFallBakersTrough", "DreamFallFlour", "FoodDough")]
    [TestCase("DreamFallLoom", "CottonBol", "MaterialCloth1")]
    public async Task ProcessMaterial(string bench, string input, string output)
    {
        await AddAtmosphere();
        var station = ToServer(await SpawnTarget(bench));
        await InteractUsing(input);
        var work = SEntMan.GetComponent<DreamFallWorkshopComponent>(station);
        Assert.That(work.Product, Is.Not.Null);
        await Pair.RunSeconds(5f);
        Assert.That(work.Product, Is.Null);
        await FindEntity((output, 1));
    }

    [Test]
    public async Task PickPumpkin()
    {
        await AddAtmosphere();
        await SpawnTarget("DreamFallWildPumpkinPatch");
        await Interact(awaitDoAfters: true);
        await FindEntity(("FoodPumpkin", 1));
    }

    [Test]
    public async Task HammerOutDaggers()
    {
        await AddAtmosphere();
        var anvil = ToServer(await SpawnTarget("DreamFallAnvil"));
        await PlaceInHands("DreamFallGearIronIngot");
        var state = SEntMan.GetComponent<DreamFallAnvilComponent>(anvil);
        await Server.WaitAssertion(() =>
        {
            var name = Server.ProtoMan.Index<EntityPrototype>("DreamFallGearIronDagger").Name;
            var plan = _verbs.GetLocalVerbs(anvil, SPlayer, typeof(Verb))
                .Single(v => v.Text.Contains(name) && v.Text.Contains("× 2"));
            _verbs.ExecuteVerb(plan, SPlayer, anvil);
            Assert.That(state.Current?.Product, Is.EqualTo("DreamFallGearIronDagger"));
        });
        await RunTicks(3);
        var hammer = ToServer(await PlaceInHands("DreamFallGearSmithingHammer"));
        await Interact();
        await Server.WaitAssertion(() =>
        {
            Assert.That(state.Hits, Is.EqualTo(1));
            Assert.That(SEntMan.System<DreamFallAnvilSystem>().Strike(anvil, SPlayer, hammer), Is.False);
        });
        await Pair.RunSeconds(1f);
        await Interact();
        Assert.That(state.Current, Is.Null);
        var forged = await DoEntityLookup();
        Assert.That(forged.Count(item => SEntMan.GetComponent<Robust.Shared.GameObjects.MetaDataComponent>(item)
            .EntityPrototype?.ID == "DreamFallGearIronDagger"), Is.EqualTo(2));
    }

    [TestCase("DreamFallGearIronOreChunk", "DreamFallGearIronIngot")]
    [TestCase("DreamFallGearIronIngot", "DreamFallGearSteelIngot")]
    [TestCase("DreamFallTinOreChunk", "DreamFallGearTinIngot")]
    [TestCase("DreamFallCopperOreChunk", "DreamFallGearCopperIngot")]
    [TestCase("GoldOre1", "DreamFallGearGoldIngot")]
    [TestCase("SilverOre1", "DreamFallGearSilverIngot")]
    public async Task SmeltBars(string ore, string bar)
    {
        await AddAtmosphere();
        var forge = ToServer(await SpawnTarget("DreamFallSmithingForge"));
        await InteractUsing("DreamFallGearCoalChunk");
        await InteractUsing(ore);
        Assert.That(SEntMan.GetComponent<DreamFallForgeComponent>(forge).Heat, Is.EqualTo(1));
        await FindEntity((bar, 1));
    }

    [Test]
    public async Task BakeBread()
    {
        await AddAtmosphere();
        var hearth = ToServer(await SpawnTarget("DreamFallWallLogFireplace"));
        await InteractUsing("FoodDough");
        var fire = SEntMan.GetComponent<DreamFallHearthComponent>(hearth);
        Assert.That(fire.Fuel, Is.EqualTo(2));
        Assert.That(fire.Meal, Is.Not.Null);
        await Pair.RunSeconds(7f);
        Assert.That(fire.Meal, Is.Null);
        await FindEntity(("FoodBreadPlain", 1));
        await InteractUsing("MaterialWoodPlank1");
        Assert.That(fire.Fuel, Is.EqualTo(5));
    }

    [TestCase(StrikeZone.Arms)]
    [TestCase(StrikeZone.Legs)]
    public async Task AimedStrike(StrikeZone zone)
    {
        await AddAtmosphere();
        var victim = ToServer(await SpawnTarget("MobHuman"));
        var blade = ToServer(await PlaceInHands("DreamFallParryingDagger"));
        await Pair.RunSeconds(2f);
        await Server.WaitAssertion(() =>
        {
            var aim = _verbs.GetLocalVerbs(blade, SPlayer, typeof(Verb))
                .Single(v => v.Text == DreamFallVerbSystem.ZoneName(zone));
            _verbs.ExecuteVerb(aim, SPlayer, blade);
            var fighter = SEntMan.GetComponent<DreamFallFighterComponent>(SPlayer);
            Assert.That(fighter.Aim, Is.EqualTo(zone));
            _combat.SetInCombatMode(SPlayer, true);
            fighter.Practice = 4;
            var weapon = SEntMan.GetComponent<MeleeWeaponComponent>(blade);
            Assert.That(_melee.AttemptLightAttack(SPlayer, blade, weapon, victim), Is.True);
            Assert.That(fighter.Skill, Is.EqualTo(1));
            var wounds = SEntMan.GetComponent<DreamFallFighterComponent>(victim);
            Assert.That(wounds.Cuts[(int)zone], Is.Positive);
            Assert.That(wounds.ArmPenalty > 0, Is.EqualTo(zone == StrikeZone.Arms));
            Assert.That(wounds.LegPenalty > 0, Is.EqualTo(zone == StrikeZone.Legs));
            Assert.That(wounds.Cuts[(int)StrikeZone.Head], Is.Zero);
        });
    }

    [TestCase(true, "DreamFallParryingDagger", true)]
    [TestCase(false, "DreamFallParryingDagger", false)]
    [TestCase(true, "CombatKnife", false)]
    public async Task LightStrike(bool defending, string prototype, bool blocked)
    {
        await AddAtmosphere();
        var attacker = ToServer(await SpawnTarget(new EntProtoId("MobHuman")));
        var dagger = ToServer(await PlaceInHands(new EntProtoId(prototype)));
        await Pair.RunSeconds(2f);

        await Server.WaitAssertion(() =>
        {
            _combat.SetInCombatMode(SPlayer, defending);
            _combat.SetInCombatMode(attacker, true);
            var fists = SEntMan.GetComponent<MeleeWeaponComponent>(attacker);
            var weapon = SEntMan.GetComponent<MeleeWeaponComponent>(dagger);
            var body = SEntMan.GetComponent<DamageableComponent>(SPlayer);
            var before = _damage.GetPositiveDamage((SPlayer, body)).GetTotal();
            var previousCooldown = weapon.NextAttack;
            var stamina = SEntMan.GetComponent<StaminaComponent>(SPlayer);
            var spent = stamina.StaminaDamage;
            Assert.That(_melee.AttemptLightAttack(attacker, attacker, fists, SPlayer), Is.True);
            Assert.That(_damage.GetPositiveDamage((SPlayer, body)).GetTotal() == before, Is.EqualTo(blocked));
            Assert.That(weapon.NextAttack > previousCooldown, Is.EqualTo(blocked));
            if (blocked)
                Assert.That(stamina.StaminaDamage, Is.GreaterThan(spent));
        });
    }
}
