using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client.Lobby.UI;

public sealed class LobbyPattern : Control
{
    public Texture? Texture { get; set; }

    public LobbyPattern()
    {
        RectClipContent = true;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        handle.DrawRect(PixelSizeBox, Color.FromHex("#100000"));
        if (Texture is not { Width: > 0, Height: > 0 } pattern)
            return;
        for (var y = 0; y < PixelHeight; y += pattern.Height)
        for (var x = 0; x < PixelWidth; x += pattern.Width)
            handle.DrawTexture(pattern, new System.Numerics.Vector2(x, y));
    }
}
