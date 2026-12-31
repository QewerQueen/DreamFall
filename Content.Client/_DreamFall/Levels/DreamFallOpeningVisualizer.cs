using System.Numerics;
using Content.Shared._DreamFall.Levels;
using Content.Shared.Maps;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Map;
using Robust.Shared.Utility;

namespace Content.Client._DreamFall.Levels;

public sealed partial class DreamFallOpeningVisualizer : VisualizerSystem<DreamFallOpeningComponent>
{
    [Dependency] private ITileDefinitionManager _tiles = default!;

    protected override void OnAppearanceChange(EntityUid uid, DreamFallOpeningComponent component,
        ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        if (!args.TryGetData<int>(DreamFallView.Depth, out var depth) || depth <= 0 ||
            !args.TryGetData<ushort>(DreamFallView.Floor, out var id) ||
            _tiles[id] is not ContentTileDefinition { Sprite: { } path })
        {
            SpriteSystem.LayerSetColor((uid, args.Sprite), 0, Color.Black);
            return;
        }

        args.TryGetData<byte>(DreamFallView.Variant, out var variant);
        var texture = SpriteSystem.Frame0(new SpriteSpecifier.Texture(path));
        if (texture.Width > 32 && texture.Height >= 32)
        {
            var x = 32 * Math.Min((int)variant, texture.Width / 32 - 1);
            texture = new AtlasTexture(texture, UIBox2.FromDimensions(new Vector2(x, 0), new Vector2(32)));
        }
        var light = MathF.Max(0.18f, 0.66f - 0.12f * depth);
        SpriteSystem.LayerSetTexture((uid, args.Sprite), 0, texture);
        SpriteSystem.LayerSetColor((uid, args.Sprite), 0, new Color(light, light, light + 0.06f));
    }
}
