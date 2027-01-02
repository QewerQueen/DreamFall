using System.Numerics;

namespace Content.Client.Clothing;

internal static class DreamFallFit
{
    // The prepared variants already contain their own vertical shift.
    internal static bool Short(string race) => race is "DreamFallMountainDwarf" or "DreamFallJarositeDwarf"
        or "DreamFallDwarfOrc" or "DreamFallKobold" or "DreamFallFormikrag" or "DreamFallHalfling";

    internal static (Vector2 Offset, Vector2 Scale) Get(string race, bool female, string slot, string variant)
    {
        if (slot is "shoes" or "feet")
            return (Vector2.Zero, Vector2.One);

        var small = Short(race);
        var fitted = variant.EndsWith("_dwarf", StringComparison.Ordinal);
        var tailored = variant.StartsWith("_f", StringComparison.Ordinal);
        if (slot == "legs")
        {
            // Keep the hem at row 30 when only human trousers are available.
            if (!small || fitted)
                return (Vector2.Zero, Vector2.One);
            return (new Vector2(0, -4f / 32), new Vector2(1, 10f / 14));
        }

        var head = slot is "head" or "mask" or "mouth";
        var top = race switch
        {
            "DreamFallFormikrag" or "DreamFallKobold" or "DreamFallHalfling" => 15,
            "DreamFallMountainDwarf" or "DreamFallJarositeDwarf" or "DreamFallDwarfOrc" => female ? 15 : 14,
            "DreamFallHollowKin" => female ? 11 : 9,
            "DreamFallElf" => female ? 10 : 9,
            "DreamFallHalfOrc" => 9,
            "DreamFallTriton" => female ? 10 : 11,
            "DreamFallMedicator" or "DreamFallHarpy" or "DreamFallDarkElf" or "DreamFallSnowElf" => 10,
            "DreamFallRakshari" => 8,
            _ => female ? 11 : 10,
        };
        var source = 10 + (tailored ? 1 : 0) + (fitted ? 4 : 0);
        var shift = top - source;
        if (head && race == "DreamFallFormikrag")
            shift -= 3;
        if (head && race == "DreamFallKobold")
            shift--;
        if (small && !fitted && slot is "jumpsuit" or "outerClothing" or "cloak")
            return (new Vector2(0, -(shift - 1) / 32f), new Vector2(1, 0.84f));
        return (new Vector2(0, -shift / 32f), Vector2.One);
    }
}
