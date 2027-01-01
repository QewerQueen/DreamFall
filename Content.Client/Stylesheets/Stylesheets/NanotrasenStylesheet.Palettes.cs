using Content.Client.Stylesheets.Palette;

namespace Content.Client.Stylesheets.Stylesheets;

public partial class NanotrasenStylesheet
{
    public override ColorPalette PrimaryPalette { get; } = ColorPalette.FromHexBase("#485144");
    public override ColorPalette SecondaryPalette { get; } = ColorPalette.FromHexBase("#2c342e");
    public override ColorPalette PositivePalette => Palettes.Green;
    public override ColorPalette NegativePalette => Palettes.Red;
    public override ColorPalette HighlightPalette { get; } = ColorPalette.FromHexBase("#c8bd8c");
}
