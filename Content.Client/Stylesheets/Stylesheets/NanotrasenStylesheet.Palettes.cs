using Content.Client.Stylesheets.Palette;

namespace Content.Client.Stylesheets.Stylesheets;

public partial class NanotrasenStylesheet
{
    public override ColorPalette PrimaryPalette { get; } = ColorPalette.FromHexBase("#7b5353");
    public override ColorPalette SecondaryPalette { get; } = ColorPalette.FromHexBase("#493035");
    public override ColorPalette PositivePalette => Palettes.Green;
    public override ColorPalette NegativePalette => Palettes.Red;
    public override ColorPalette HighlightPalette { get; } = ColorPalette.FromHexBase("#d59a58");
}
