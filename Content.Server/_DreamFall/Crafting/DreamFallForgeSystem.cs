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
        var message = Process(uid, args.Used, out _);
        _popup.PopupEntity(Loc.GetString(message), uid, args.User);
    }

    public string Process(EntityUid uid, EntityUid input, out EntityUid? product)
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
        EntProtoId result = smelting ? Content.Shared._DreamFall.Crafting.DreamFallRecipes.Steel : Content.Shared._DreamFall.Crafting.DreamFallRecipes.Dagger;
        product = SpawnAtPosition(result, Transform(uid).Coordinates);
        return smelting ? "dreamfall-forge-steel" : "dreamfall-forge-blade";
    }
}
