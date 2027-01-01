using Robust.Shared.Prototypes;

namespace Content.Shared._DreamFall.Crafting;

[RegisterComponent]
public sealed partial class DreamFallWorkshopComponent : Component
{
    [DataField(required: true)] public Dictionary<string, EntProtoId> Recipes = new();
    public EntProtoId? Product;
    public float Remaining;
}

public static class DreamFallRecipes
{
    public static readonly Dictionary<string, EntProtoId> Meals = new()
    {
        ["FoodMeat"] = "FoodMeatCooked",
        ["FoodMeatChicken"] = "FoodMeatChickenCooked",
        ["FoodMeatCutlet"] = "FoodMeatCutletCooked",
        ["FoodPotato"] = "FoodSoupPotato",
        ["FoodEgg"] = "FoodEggBoiled",
        ["FoodDough"] = "FoodBreadPlain",
    };

    public static readonly EntProtoId Steel = "SheetSteel1";
    public static readonly EntProtoId Dagger = "DreamFallParryingDagger";
}
