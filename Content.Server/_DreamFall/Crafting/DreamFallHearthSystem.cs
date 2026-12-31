using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Content.Shared.Verbs;
using Robust.Shared.Prototypes;

namespace Content.Server._DreamFall.Crafting;

public sealed partial class DreamFallHearthSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedStackSystem _stacks = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    private static readonly Dictionary<string, EntProtoId> Recipes = new()
    {
        ["FoodMeat"] = "FoodMeatCooked",
        ["FoodMeatChicken"] = "FoodMeatChickenCooked",
        ["FoodMeatCutlet"] = "FoodMeatCutletCooked",
        ["FoodPotato"] = "FoodSoupPotato",
        ["FoodEgg"] = "FoodEggBoiled",
        ["FoodDough"] = "FoodBreadPlain",
    };

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DreamFallHearthComponent, InteractUsingEvent>(OnUse);
        SubscribeLocalEvent<DreamFallHearthComponent, GetVerbsEvent<Verb>>(OnInspect);
    }

    private void OnInspect(EntityUid uid, DreamFallHearthComponent hearth, GetVerbsEvent<Verb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;
        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("dreamfall-hearth-inspect"),
            Act = () => _popup.PopupEntity(Loc.GetString("dreamfall-hearth-report",
                ("fuel", hearth.Fuel), ("seconds", MathF.Ceiling(hearth.Remaining))), uid, args.User)
        });
    }

    private void OnUse(EntityUid uid, DreamFallHearthComponent hearth, InteractUsingEvent args)
    {
        if (args.Handled || !_hands.IsHolding(args.User, args.Used))
            return;
        args.Handled = true;
        _popup.PopupEntity(Loc.GetString(StartCooking(hearth, args.Used)), uid, args.User);
    }

    public string StartCooking(DreamFallHearthComponent hearth, EntityUid item)
    {
        if (TerminatingOrDeleted(item) || EntityManager.IsQueuedForDeletion(item))
            return "dreamfall-hearth-invalid";

        if (TryComp<StackComponent>(item, out var stack) && stack.StackTypeId == "WoodPlank")
        {
            if (hearth.Fuel > 3)
                return "dreamfall-hearth-full";
            if (!_stacks.TryUse((item, stack), 1))
                return "dreamfall-hearth-invalid";
            hearth.Fuel += 3;
            return "dreamfall-hearth-fueled";
        }

        if (hearth.Meal != null)
            return "dreamfall-hearth-busy";
        if (hearth.Fuel == 0)
            return "dreamfall-hearth-cold";
        if (MetaData(item).EntityPrototype is not { } prototype || !Recipes.TryGetValue(prototype.ID, out var meal))
            return "dreamfall-hearth-invalid";

        QueueDel(item);
        hearth.Fuel--;
        hearth.Meal = meal;
        hearth.Remaining = 6f;
        return "dreamfall-hearth-cooking";
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var query = EntityQueryEnumerator<DreamFallHearthComponent>();
        while (query.MoveNext(out var uid, out var hearth))
        {
            if (hearth.Meal is not { } meal)
                continue;
            hearth.Remaining = MathF.Max(0f, hearth.Remaining - frameTime);
            if (hearth.Remaining > 0)
                continue;
            hearth.Meal = null;
            SpawnAtPosition(meal, Transform(uid).Coordinates);
            _popup.PopupEntity(Loc.GetString("dreamfall-hearth-ready"), uid);
        }
    }
}
