using System.Numerics;

namespace Content.Client.Clothing;

// Offsets are in 32-pixel source cells. The normal inventory slot offset is applied later.
internal static class DreamFallFit
{
    internal static (string Suffix, Vector2 Offset) Get(string race, bool female, string slot)
    {
        var shortBody = race is "DreamFallMountainDwarf" or "DreamFallJarositeDwarf" or "DreamFallDwarfOrc"
            or "DreamFallKobold" or "DreamFallFormikrag" or "DreamFallHalfling";
        var suffix = (female ? "_f" : "") + (shortBody ? "_dwarf" : "");
        var height = slot is "shoes" or "feet" ? 0 : shortBody ? -4 : female ? -1 : 0;
        return (suffix, new Vector2(0, height / 32f));
    }
}
