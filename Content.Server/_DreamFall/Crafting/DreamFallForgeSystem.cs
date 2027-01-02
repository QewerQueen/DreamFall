using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Robust.Shared.Prototypes;

namespace Content.Server._DreamFall.Crafting;

public sealed partial class DreamFallForgeSystem : EntitySystem
{
    [Dependency] private SharedStackSystem _stacks = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallForgeComponent, InteractUsingEvent>(OnUse);
    }

    private void OnUse(EntityUid uid, DreamFallForgeComponent forge, InteractUsingEvent args)
    {
        if (args.Handled)
            return;
        args.Handled = true;
        var message = Process(uid, args.Used, out _, args.User);
        _popup.PopupEntity(Loc.GetString(message), uid, args.User);
    }

    public string Process(EntityUid uid, EntityUid input, out EntityUid? product, EntityUid? user = null)
    {
        product = null;
        if (!TryComp<DreamFallForgeComponent>(uid, out var forge) ||
            !TryComp<StackComponent>(input, out var stack) || TerminatingOrDeleted(input))
            return "dreamfall-forge-help";

        if (stack.StackTypeId == "Coal")
        {
            if (forge.Heat > 0)
                return "dreamfall-forge-hot";
            if (!_stacks.TryUse((input, stack), 1))
                return "dreamfall-forge-help";
            forge.Heat = 2;
            if (TryComp<Combat.DreamFallFighterComponent>(user, out var smith))
                forge.Heat += Math.Clamp(smith.Skills.GetValueOrDefault("blacksmithing") / 30, 0, 2);
            return "dreamfall-forge-lit";
        }

        var smelting = stack.StackTypeId == "SteelOre";
        if (!smelting && stack.StackTypeId != "Steel")
            return "dreamfall-forge-help";
        if (forge.Heat == 0)
            return "dreamfall-forge-cold";
        if (!_stacks.TryUse((input, stack), 1))
            return "dreamfall-forge-help";

        forge.Heat--;
        EntityManager.System<Robust.Shared.Audio.Systems.SharedAudioSystem>()
            .PlayPvs(new Robust.Shared.Audio.SoundPathSpecifier("/Audio/_DreamFall/grind.ogg"), uid);
        EntProtoId result = smelting ? Content.Shared._DreamFall.Crafting.DreamFallRecipes.Steel : Content.Shared._DreamFall.Crafting.DreamFallRecipes.Dagger;
        product = SpawnAtPosition(result, Transform(uid).Coordinates);
        return smelting ? "dreamfall-forge-steel" : "dreamfall-forge-blade";
    }
}
