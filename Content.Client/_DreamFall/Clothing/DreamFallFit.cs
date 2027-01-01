using System.Numerics;

namespace Content.Client.Clothing;

// Offsets are in 32-pixel source cells. The normal inventory slot offset is applied later.
internal static class DreamFallFit
{
    internal static (string Suffix, Vector2 Offset) Get(string race, bool female, string slot)
    {
        var suffix = female ? "_f" : "";
        Vector2 pixels = default;
        switch ((race, female))
        {
            case ("DreamFallHuman", false) or ("DreamFallHalfElf", false) or ("DreamFallHalfOrc", false) or ("DreamFallHalfOrc", true) or ("DreamFallHalfKin", false) or ("DreamFallAasimar", false) or ("DreamFallTiefling", false) or ("DreamFallRevenant", false) or ("DreamFallMetalConstruct", false) or ("DreamFallMurkling", false) or ("DreamFallWildKin", false) or ("DreamFallTabaxi", false) or ("DreamFallVenardine", false) or ("DreamFallLupian", false) or ("DreamFallAxian", false) or ("DreamFallFluvian", false) or ("DreamFallZardman", false) or ("DreamFallDrakian", false):
                suffix = "";
                pixels = slot.ToLowerInvariant() switch
                {
                    "back" => new System.Numerics.Vector2(0, 1),
                    "belt" => new System.Numerics.Vector2(0, 1),
                    "cloak" => new System.Numerics.Vector2(0, 1),
                    "gloves" => new System.Numerics.Vector2(0, 1),
                    "hands" => new System.Numerics.Vector2(0, 1),
                    "head" => new System.Numerics.Vector2(0, 1),
                    "jumpsuit" => new System.Numerics.Vector2(0, 1),
                    "mask" => new System.Numerics.Vector2(0, 1),
                    "mouth" => new System.Numerics.Vector2(0, 1),
                    "neck" => new System.Numerics.Vector2(0, 1),
                    "outerclothing" => new System.Numerics.Vector2(0, 1),
                    "pants" => new System.Numerics.Vector2(0, 1),
                    "ring" => new System.Numerics.Vector2(0, 1),
                    "suitstorage" => new System.Numerics.Vector2(0, 1),
                    "wrists" => new System.Numerics.Vector2(0, 1),
                    _ => default
                };
                break;
            case ("DreamFallHuman", true) or ("DreamFallWoodElf", true) or ("DreamFallSunElf", true) or ("DreamFallDarkElf", true) or ("DreamFallHalfElf", true) or ("DreamFallHalfKin", true) or ("DreamFallAasimar", true) or ("DreamFallTiefling", true) or ("DreamFallRevenant", true) or ("DreamFallMetalConstruct", true) or ("DreamFallMurkling", true) or ("DreamFallWildKin", true) or ("DreamFallTabaxi", true) or ("DreamFallVenardine", true) or ("DreamFallLupian", true) or ("DreamFallAxian", true) or ("DreamFallFluvian", true) or ("DreamFallZardman", true) or ("DreamFallDrakian", true) or ("DreamFallAuRa", true):
                suffix = "_f";
                pixels = slot.ToLowerInvariant() switch
                {
                    "back" => new System.Numerics.Vector2(0, -1),
                    "head" => new System.Numerics.Vector2(0, -1),
                    "mask" => new System.Numerics.Vector2(0, -1),
                    "mouth" => new System.Numerics.Vector2(0, -1),
                    "neck" => new System.Numerics.Vector2(0, -1),
                    "ring" => new System.Numerics.Vector2(0, -1),
                    "suitstorage" => new System.Numerics.Vector2(0, -1),
                    _ => default
                };
                break;
            case ("DreamFallMountainDwarf", false):
                suffix = "_dwarf";
                pixels = slot.ToLowerInvariant() switch
                {
                    "back" => new System.Numerics.Vector2(0, -4),
                    "belt" => new System.Numerics.Vector2(0, -5),
                    "hands" => new System.Numerics.Vector2(0, -3),
                    "head" => new System.Numerics.Vector2(0, -4),
                    "mask" => new System.Numerics.Vector2(0, -4),
                    "mouth" => new System.Numerics.Vector2(0, -4),
                    "neck" => new System.Numerics.Vector2(0, -4),
                    "suitstorage" => new System.Numerics.Vector2(0, -4),
                    _ => default
                };
                break;
            case ("DreamFallMountainDwarf", true) or ("DreamFallGnome", true):
                suffix = "_f_dwarf";
                pixels = slot.ToLowerInvariant() switch
                {
                    "back" => new System.Numerics.Vector2(0, -5),
                    "belt" => new System.Numerics.Vector2(0, -5),
                    "gloves" => new System.Numerics.Vector2(0, -4),
                    "hands" => new System.Numerics.Vector2(0, -4),
                    "head" => new System.Numerics.Vector2(0, -5),
                    "mask" => new System.Numerics.Vector2(0, -5),
                    "mouth" => new System.Numerics.Vector2(0, -5),
                    "neck" => new System.Numerics.Vector2(0, -5),
                    "ring" => new System.Numerics.Vector2(0, -4),
                    "suitstorage" => new System.Numerics.Vector2(0, -5),
                    "wrists" => new System.Numerics.Vector2(0, -4),
                    _ => default
                };
                break;
            case ("DreamFallGnome", false):
                suffix = "_f_dwarf";
                pixels = slot.ToLowerInvariant() switch
                {
                    "back" => new System.Numerics.Vector2(0, -4),
                    "belt" => new System.Numerics.Vector2(0, -5),
                    "gloves" => new System.Numerics.Vector2(0, -4),
                    "hands" => new System.Numerics.Vector2(0, -4),
                    "head" => new System.Numerics.Vector2(0, -5),
                    "mask" => new System.Numerics.Vector2(0, -5),
                    "mouth" => new System.Numerics.Vector2(0, -5),
                    "neck" => new System.Numerics.Vector2(0, -5),
                    "suitstorage" => new System.Numerics.Vector2(0, -4),
                    "wrists" => new System.Numerics.Vector2(0, -4),
                    _ => default
                };
                break;
            case ("DreamFallWoodElf", false):
                suffix = "_f";
                pixels = slot.ToLowerInvariant() switch
                {
                    "back" => new System.Numerics.Vector2(0, 1),
                    "belt" => new System.Numerics.Vector2(0, 1),
                    "cloak" => new System.Numerics.Vector2(0, 2),
                    "head" => new System.Numerics.Vector2(0, 1),
                    "jumpsuit" => new System.Numerics.Vector2(0, 2),
                    "mask" => new System.Numerics.Vector2(0, 1),
                    "mouth" => new System.Numerics.Vector2(0, 1),
                    "neck" => new System.Numerics.Vector2(0, 1),
                    "outerclothing" => new System.Numerics.Vector2(0, 2),
                    "ring" => new System.Numerics.Vector2(0, 1),
                    "suitstorage" => new System.Numerics.Vector2(0, 1),
                    _ => default
                };
                break;
            case ("DreamFallSunElf", false) or ("DreamFallDarkElf", false):
                suffix = "_f";
                pixels = slot.ToLowerInvariant() switch
                {
                    "cloak" => new System.Numerics.Vector2(0, 1),
                    "gloves" => new System.Numerics.Vector2(0, -1),
                    "jumpsuit" => new System.Numerics.Vector2(0, 1),
                    "outerclothing" => new System.Numerics.Vector2(0, 1),
                    "wrists" => new System.Numerics.Vector2(0, -1),
                    _ => default
                };
                break;
            case ("DreamFallGoblin", false) or ("DreamFallVerminvolk", false):
                suffix = "_f_dwarf";
                pixels = slot.ToLowerInvariant() switch
                {
                    "back" => new System.Numerics.Vector2(0, -4),
                    "belt" => new System.Numerics.Vector2(0, -4),
                    "gloves" => new System.Numerics.Vector2(0, -4),
                    "hands" => new System.Numerics.Vector2(0, -3),
                    "head" => new System.Numerics.Vector2(0, -4),
                    "mask" => new System.Numerics.Vector2(0, -5),
                    "mouth" => new System.Numerics.Vector2(0, -4),
                    "neck" => new System.Numerics.Vector2(0, -4),
                    "ring" => new System.Numerics.Vector2(0, -4),
                    "suitstorage" => new System.Numerics.Vector2(0, -4),
                    "wrists" => new System.Numerics.Vector2(0, -4),
                    _ => default
                };
                break;
            case ("DreamFallGoblin", true) or ("DreamFallVerminvolk", true):
                suffix = "_f_dwarf";
                pixels = slot.ToLowerInvariant() switch
                {
                    "back" => new System.Numerics.Vector2(0, -5),
                    "belt" => new System.Numerics.Vector2(0, -4),
                    "gloves" => new System.Numerics.Vector2(0, -4),
                    "hands" => new System.Numerics.Vector2(0, -4),
                    "head" => new System.Numerics.Vector2(0, -5),
                    "mask" => new System.Numerics.Vector2(0, -5),
                    "mouth" => new System.Numerics.Vector2(0, -5),
                    "neck" => new System.Numerics.Vector2(0, -5),
                    "ring" => new System.Numerics.Vector2(0, -5),
                    "suitstorage" => new System.Numerics.Vector2(0, -5),
                    "wrists" => new System.Numerics.Vector2(0, -4),
                    _ => default
                };
                break;
            case ("DreamFallKobold", false):
                suffix = "_f_dwarf";
                pixels = slot.ToLowerInvariant() switch
                {
                    "back" => new System.Numerics.Vector2(0, -3),
                    "belt" => new System.Numerics.Vector2(0, -4),
                    "gloves" => new System.Numerics.Vector2(0, -3),
                    "hands" => new System.Numerics.Vector2(0, -3),
                    "head" => new System.Numerics.Vector2(0, -4),
                    "mask" => new System.Numerics.Vector2(0, -4),
                    "mouth" => new System.Numerics.Vector2(0, -4),
                    "neck" => new System.Numerics.Vector2(0, -4),
                    "suitstorage" => new System.Numerics.Vector2(0, -3),
                    "wrists" => new System.Numerics.Vector2(0, -3),
                    _ => default
                };
                break;
            case ("DreamFallKobold", true):
                suffix = "_f_dwarf";
                pixels = slot.ToLowerInvariant() switch
                {
                    "back" => new System.Numerics.Vector2(0, -4),
                    "belt" => new System.Numerics.Vector2(0, -4),
                    "gloves" => new System.Numerics.Vector2(0, -4),
                    "hands" => new System.Numerics.Vector2(0, -4),
                    "head" => new System.Numerics.Vector2(0, -5),
                    "mask" => new System.Numerics.Vector2(0, -5),
                    "mouth" => new System.Numerics.Vector2(0, -5),
                    "neck" => new System.Numerics.Vector2(0, -5),
                    "ring" => new System.Numerics.Vector2(0, -4),
                    "suitstorage" => new System.Numerics.Vector2(0, -4),
                    "wrists" => new System.Numerics.Vector2(0, -4),
                    _ => default
                };
                break;
            case ("DreamFallAuRa", false):
                suffix = "";
                pixels = slot.ToLowerInvariant() switch
                {
                    "back" => new System.Numerics.Vector2(0, 1),
                    "belt" => new System.Numerics.Vector2(0, 1),
                    "cloak" => new System.Numerics.Vector2(0, 1),
                    "gloves" => new System.Numerics.Vector2(0, 1),
                    "hands" => new System.Numerics.Vector2(0, 1),
                    "head" => new System.Numerics.Vector2(0, 1),
                    "jumpsuit" => new System.Numerics.Vector2(0, 1),
                    "mask" => new System.Numerics.Vector2(0, 1),
                    "mouth" => new System.Numerics.Vector2(0, 1),
                    "neck" => new System.Numerics.Vector2(0, 1),
                    "outerclothing" => new System.Numerics.Vector2(0, 1),
                    "ring" => new System.Numerics.Vector2(0, 1),
                    "suitstorage" => new System.Numerics.Vector2(0, 1),
                    "wrists" => new System.Numerics.Vector2(0, 1),
                    _ => default
                };
                break;
        }
        return (suffix, pixels / 32f);
    }
}
