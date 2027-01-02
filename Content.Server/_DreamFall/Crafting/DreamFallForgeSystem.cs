using Content.Shared.Interaction;
using Content.Shared.Verbs;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Robust.Shared.Prototypes;

namespace Content.Server._DreamFall.Crafting;

public sealed partial class DreamFallForgeSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedStackSystem _stacks = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallForgeComponent, InteractUsingEvent>(OnUse);
        SubscribeLocalEvent<DreamFallForgeComponent, GetVerbsEvent<Verb>>(OnVerbs);
    }

    private void OnVerbs(EntityUid uid, DreamFallForgeComponent forge, GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;

        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("df-forge-check", ("heat", forge.Heat)),
            Act = () => _popup.PopupEntity(Loc.GetString("dreamfall-forge-help"), uid, args.User),
        });
        if (args.Using is { } bar && MetaData(bar).EntityPrototype?.ID == "DreamFallGearCopperIngot")
        {
            foreach (var other in _hands.EnumerateHeld(args.User))
            {
                if (MetaData(other).EntityPrototype?.ID != "DreamFallGearTinIngot")
                    continue;
                args.Verbs.Add(new Verb
                {
                    Text = Loc.GetString("df-forge-bronze"),
                    Act = () =>
                    {
                        var message = Alloy(uid, args.User, bar, other);
                        _popup.PopupEntity(Loc.GetString(message), uid, args.User);
                    },
                });
                break;
            }
        }
        if (args.Using is not { } ore || !TryComp<StackComponent>(ore, out var stack) || stack.StackTypeId != "SteelOre")
            return;

        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("df-forge-iron"),
            Act = () =>
            {
                if (!_hands.IsHolding(args.User, ore))
                    return;
                var message = Process(uid, ore, out _, args.User, true);
                _popup.PopupEntity(Loc.GetString(message), uid, args.User);
            },
        });
    }

    private void OnUse(EntityUid uid, DreamFallForgeComponent forge, InteractUsingEvent args)
    {
        if (args.Handled)
            return;
        args.Handled = true;
        var message = Process(uid, args.Used, out _, args.User);
        _popup.PopupEntity(Loc.GetString(message), uid, args.User);
    }

    public string Alloy(EntityUid forge, EntityUid user, EntityUid copper, EntityUid tin)
    {
        if (!TryComp<DreamFallForgeComponent>(forge, out var furnace) ||
            !_hands.IsHolding(user, copper) || !_hands.IsHolding(user, tin) ||
            EntityManager.IsQueuedForDeletion(copper) || EntityManager.IsQueuedForDeletion(tin) ||
            MetaData(copper).EntityPrototype?.ID != "DreamFallGearCopperIngot" ||
            MetaData(tin).EntityPrototype?.ID != "DreamFallGearTinIngot")
            return "dreamfall-forge-help";
        if (furnace.Heat <= 0)
            return "dreamfall-forge-cold";
        furnace.Heat--;
        QueueDel(copper);
        QueueDel(tin);
        for (var i = 0; i < 2; i++)
            SpawnAtPosition("DreamFallGearBronzeIngot", Transform(forge).Coordinates);
        return "df-forge-ingot";
    }

    private bool Consume(EntityUid input, StackComponent? stack)
    {
        if (stack != null)
            return _stacks.TryUse((input, stack), 1);
        QueueDel(input);
        return true;
    }

    public string Process(EntityUid uid, EntityUid input, out EntityUid? product, EntityUid? user = null, bool iron = false)
    {
        product = null;
        if (!TryComp<DreamFallForgeComponent>(uid, out var forge) || TerminatingOrDeleted(input) ||
            EntityManager.IsQueuedForDeletion(input))
            return "dreamfall-forge-help";

        var stack = CompOrNull<StackComponent>(input);
        var id = MetaData(input).EntityPrototype?.ID;
        if (stack?.StackTypeId == "Coal" || id == "DreamFallGearCoalChunk")
        {
            if (forge.Heat > 0)
                return "dreamfall-forge-hot";
            if (!Consume(input, stack))
                return "dreamfall-forge-help";
            forge.Heat = 2;
            if (TryComp<Combat.DreamFallFighterComponent>(user, out var smith))
                forge.Heat += Math.Clamp(smith.Skills.GetValueOrDefault("blacksmithing") / 30, 0, 2);
            return "dreamfall-forge-lit";
        }

        var output = id switch
        {
            "DreamFallGearIronOreChunk" => "DreamFallGearIronIngot",
            "DreamFallGearIronIngot" => "DreamFallGearSteelIngot",
            "DreamFallCopperOreChunk" or "DreamFallGearCopperOreChunk" => "DreamFallGearCopperIngot",
            "DreamFallTinOreChunk" or "DreamFallGearTinOreChunk" => "DreamFallGearTinIngot",
            "DreamFallGearGoldOreChunk" => "DreamFallGearGoldIngot",
            "DreamFallGearSilverOreChunk" => "DreamFallGearSilverIngot",
            _ when stack?.StackTypeId == "GoldOre" => "DreamFallGearGoldIngot",
            _ when stack?.StackTypeId == "SilverOre" => "DreamFallGearSilverIngot",
            _ when stack?.StackTypeId == "SteelOre" && iron => "DreamFallGearIronIngot",
            _ => null,
        };
        var smelting = stack?.StackTypeId == "SteelOre";
        if (output == null && !smelting && stack?.StackTypeId != "Steel")
            return "dreamfall-forge-help";
        if (forge.Heat == 0)
            return "dreamfall-forge-cold";
        if (!Consume(input, stack))
            return "dreamfall-forge-help";

        forge.Heat--;
        EntityManager.System<Robust.Shared.Audio.Systems.SharedAudioSystem>()
            .PlayPvs(new Robust.Shared.Audio.SoundPathSpecifier("/Audio/_DreamFall/grind.ogg"), uid);
        if (output != null)
        {
            product = SpawnAtPosition(output, Transform(uid).Coordinates);
            return "df-forge-ingot";
        }
        EntProtoId result = smelting ? Content.Shared._DreamFall.Crafting.DreamFallRecipes.Steel : Content.Shared._DreamFall.Crafting.DreamFallRecipes.Dagger;
        product = SpawnAtPosition(result, Transform(uid).Coordinates);
        return smelting ? "dreamfall-forge-steel" : "dreamfall-forge-blade";
    }
}
