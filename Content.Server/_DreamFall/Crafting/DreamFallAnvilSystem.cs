using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._DreamFall.Crafting;

[RegisterComponent]
public sealed partial class DreamFallAnvilComponent : Component
{
    public DreamFallAnvilSystem.Plan? Current;
    public int Hits;
    public TimeSpan NextStrike;
}

public sealed partial class DreamFallAnvilSystem : EntitySystem
{
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly IGameTiming _clock = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;

    public sealed record Plan(string Metal, string Item, string Skill, int Difficulty, int Count = 1)
    {
        public string Input => $"DreamFallGear{Metal}Ingot";
        public string Product => "DreamFallGear" + Item;
        public int Blows => 2 + Difficulty;
    }

    // Single-bar recipes only. Multi-part assemblies need their own additional ingredients.
    private const string Tools = "blacksmithing";
    private const string Arms = "weaponsmithing";
    private const string Armour = "armorsmithing";
    public static readonly IReadOnlyList<Plan> Plans = new Plan[]
    {
        new("Tin", "PewterSpoon", Tools, 0, 2),
        new("Tin", "PewterFork", Tools, 0, 2),
        new("Copper", "CopperPot", Tools, 0),
        new("Copper", "CopperHeartplate", Armour, 0),
        new("Bronze", "BronzeChisel", Tools, 1),
        new("Bronze", "BronzeGladius", Arms, 1),
        new("Bronze", "BronzeArmingSword", Arms, 1),
        new("Iron", "IronDagger", Arms, 0, 2),
        new("Iron", "IronShortSword", Arms, 0),
        new("Iron", "IronArmingSword", Arms, 1),
        new("Iron", "HuntingKnife", Arms, 1),
        new("Iron", "Cleaver", Arms, 1),
        new("Iron", "IronBowl", Tools, 1, 2),
        new("Iron", "IronSpoon", Tools, 1, 2),
        new("Iron", "IronFork", Tools, 1, 2),
        new("Iron", "SmithingTongs", Tools, 1),
        new("Iron", "IronScissors", Tools, 1),
        new("Iron", "FryingPan", Tools, 0),
        new("Iron", "Lockpick", Tools, 1, 5),
        new("Iron", "SewingNeedle", Tools, 1, 3),
        new("Iron", "IronMailCoif", Armour, 1),
        new("Iron", "IronPlateChausses", Armour, 1),
        new("Iron", "ClothingOuterIronCuirass", Armour, 1),
        new("Iron", "ClothingShoesIronPlatedBoots", Armour, 1),
        new("Steel", "SteelDagger", Arms, 1, 2),
        new("Steel", "SteelShortSword", Arms, 2),
        new("Steel", "ArmingSword", Arms, 2),
        new("Steel", "Rapier", Arms, 2),
        new("Steel", "Sabre", Arms, 2),
        new("Steel", "Falchion", Arms, 2),
        new("Steel", "SteelScissors", Tools, 2),
        new("Steel", "SteelGoblet", Tools, 1, 3),
        new("Steel", "ClothingOuterSteelCuirass", Armour, 2),
        new("Steel", "ClothingHandsGauntlets", Armour, 4),
        new("Steel", "ClothingShoesPlateBoots", Armour, 4),
        new("Silver", "SilverGoblet", Tools, 2, 3),
        new("Silver", "SilverRapier", Arms, 3),
        new("Silver", "SilverArmingSword", Arms, 3),
        new("Silver", "SilverCombatDagger", Arms, 3, 2),
        new("Gold", "GoldenGoblet", Tools, 2, 3),
        new("Blacksteel", "BlacksteelDagger", Arms, 5, 2),
        new("Blacksteel", "BlacksteelRapier", Arms, 6),
        new("Blacksteel", "ClothingHandsBlacksteelGauntlets", Armour, 5),
        new("Blacksteel", "ClothingShoesBlacksteelPlateBoots", Armour, 5),
    };

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallAnvilComponent, GetVerbsEvent<Verb>>(Options);
        SubscribeLocalEvent<DreamFallAnvilComponent, InteractUsingEvent>(Use);
    }

    private string Name(Plan plan) => _prototypes.Index<EntityPrototype>(plan.Product).Name;

    private void Options(EntityUid uid, DreamFallAnvilComponent anvil, GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;
        if (anvil.Current is { } active)
        {
            args.Verbs.Add(new Verb
            {
                Text = Loc.GetString("df-anvil-return", ("item", Name(active))),
                Act = () =>
                {
                    if (anvil.Current != active)
                        return;
                    anvil.Current = null;
                    anvil.Hits = 0;
                    SpawnAtPosition(active.Input, Transform(uid).Coordinates);
                },
            });
            return;
        }
        if (args.Using is not { } held)
            return;
        var id = MetaData(held).EntityPrototype?.ID;
        foreach (var plan in Plans)
        {
            if (plan.Input != id)
                continue;
            args.Verbs.Add(new Verb
            {
                Category = new VerbCategory("df-skill-" + plan.Skill, null),
                Text = Loc.GetString("df-anvil-plan", ("item", Name(plan)), ("count", plan.Count)),
                Act = () =>
                {
                    if (Begin(uid, args.User, held, plan))
                        Report(uid, anvil, args.User);
                },
            });
        }
    }

    public bool Begin(EntityUid uid, EntityUid user, EntityUid bar, Plan plan)
    {
        if (!TryComp<DreamFallAnvilComponent>(uid, out var anvil) || anvil.Current != null ||
            !_hands.IsHolding(user, bar) || EntityManager.IsQueuedForDeletion(bar) ||
            MetaData(bar).EntityPrototype?.ID != plan.Input)
            return false;
        QueueDel(bar);
        anvil.Current = plan;
        anvil.Hits = 0;
        return true;
    }

    private void Report(EntityUid uid, DreamFallAnvilComponent anvil, EntityUid user)
    {
        if (anvil.Current is { } plan)
            _popup.PopupEntity(Loc.GetString("df-anvil-progress", ("item", Name(plan)),
                ("hits", plan.Blows - anvil.Hits)), uid, user);
        else
            _popup.PopupEntity(Loc.GetString("df-anvil-help"), uid, user);
    }

    private void Use(EntityUid uid, DreamFallAnvilComponent anvil, InteractUsingEvent args)
    {
        if (args.Handled || !_hands.IsHolding(args.User, args.Used))
            return;
        var id = MetaData(args.Used).EntityPrototype?.ID;
        if (id == null || !id.StartsWith("DreamFallGear", StringComparison.Ordinal))
            return;
        args.Handled = true;
        if (anvil.Current == null || !id.EndsWith("SmithingHammer", StringComparison.Ordinal))
        {
            Report(uid, anvil, args.User);
            return;
        }
        if (Strike(uid, args.User, args.Used) && anvil.Current != null)
            Report(uid, anvil, args.User);
    }

    public bool Strike(EntityUid uid, EntityUid user, EntityUid hammer)
    {
        if (!TryComp<DreamFallAnvilComponent>(uid, out var anvil) || anvil.Current is not { } plan ||
            _clock.CurTime < anvil.NextStrike || !_hands.IsHolding(user, hammer) ||
            EntityManager.IsQueuedForDeletion(hammer) || MetaData(hammer).EntityPrototype?.ID is not { } id ||
            !id.StartsWith("DreamFallGear", StringComparison.Ordinal) || !id.EndsWith("SmithingHammer", StringComparison.Ordinal))
            return false;

        var factor = TryComp<Combat.DreamFallFighterComponent>(user, out var smith) ? smith.WorkTime(plan.Skill) : 1f;
        anvil.NextStrike = _clock.CurTime + TimeSpan.FromSeconds(0.85f * factor);
        _audio.PlayPvs(new SoundPathSpecifier($"/Audio/_DreamFall/hammer{anvil.Hits % 4 + 1}.ogg"), uid);
        if (++anvil.Hits < plan.Blows)
            return true;

        anvil.Current = null;
        anvil.Hits = 0;
        for (var i = 0; i < plan.Count; i++)
            SpawnAtPosition(plan.Product, Transform(uid).Coordinates);
        _popup.PopupEntity(Loc.GetString("df-anvil-ready", ("item", Name(plan)), ("count", plan.Count)), uid);
        return true;
    }
}
