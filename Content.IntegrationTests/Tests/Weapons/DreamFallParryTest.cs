using System.Linq;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server._DreamFall.Combat;
using Content.Server._DreamFall.Crafting;
using Content.Shared.Verbs;
using Content.Shared.CombatMode;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Weapons.Melee;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Weapons;

public sealed class DreamFallParryTest : InteractionTest
{
    protected override string PlayerPrototype => "MobHuman";

    [SidedDependency(Side.Server)] private SharedCombatModeSystem _combat = default!;
    [SidedDependency(Side.Server)] private SharedMeleeWeaponSystem _melee = default!;
    [SidedDependency(Side.Server)] private DamageableSystem _damage = default!;
    [SidedDependency(Side.Server)] private SharedVerbSystem _verbs = default!;

    [Test]
    public async Task BakeBread()
    {
        await AddAtmosphere();
        var hearth = ToServer(await SpawnTarget("DreamFallHearth"));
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
