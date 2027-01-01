using System.Numerics;
using Content.Shared._DreamFall.Combat;
using Content.Shared.Humanoid;
using Robust.Client.Console;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Input;
using Robust.Shared.Timing;

namespace Content.Client._DreamFall.Combat;

/// <summary>Interactive combat doll. The 64px source atlas contains thirteen columns.</summary>
public sealed class AimDoll : Control
{
    [Dependency] private readonly IClientConsoleHost _console = default!;
    [Dependency] private readonly IEntityManager _entities = default!;
    [Dependency] private readonly IPlayerManager _player = default!;
    [Dependency] private readonly IResourceCache _resources = default!;

    private readonly TextureRect _body = new();
    private readonly TextureRect _left = new();
    private readonly TextureRect _right = new();
    private readonly Dictionary<int, Texture> _frames = new();
    private (bool, StrikeZone)? _last;

    public AimDoll()
    {
        IoCManager.InjectDependencies(this);
        SetSize = new Vector2(96);
        VerticalAlignment = VAlignment.Bottom;
        MouseFilter = MouseFilterMode.Stop;
        foreach (var rect in new[] { _body, _left, _right })
        {
            rect.MouseFilter = MouseFilterMode.Ignore;
            rect.Stretch = TextureRect.StretchMode.Scale;
            AddChild(rect);
        }
        OnKeyBindDown += args =>
        {
            if (args.Function != EngineKeyFunctions.UIClick || Width <= 0 || Height <= 0)
                return;
            var x = 1 + (int)(64 * args.RelativePosition.X / Width);
            var y = 64 - (int)(64 * args.RelativePosition.Y / Height);
            var zone = Pick(x, y);
            if (zone == null)
                return;
            _console.ExecuteCommand("dfcombat " + zone.Value);
            args.Handle();
        };
    }

    public static StrikeZone? Pick(int x, int y)
    {
        if (y is >= 40 and <= 52 && x is >= 26 and <= 40)
            return StrikeZone.Head;
        if (y is >= 15 and <= 39 && (x is >= 12 and <= 25 || x is >= 41 and <= 54))
            return StrikeZone.Arms;
        if (y is >= 20 and <= 39 && x is >= 26 and <= 40)
            return StrikeZone.Torso;
        if (y is >= 2 and <= 20 && x is >= 22 and <= 44)
            return StrikeZone.Legs;
        return null;
    }

    private Texture Frame(int cell)
    {
        if (_frames.TryGetValue(cell, out var frame))
            return frame;
        var atlas = _resources.GetResource<TextureResource>("/Textures/_DreamFall/Vanderlin/roguehud64.png").Texture;
        var origin = new Vector2(cell % 12, cell / 12) * 64;
        return _frames[cell] = new AtlasTexture(atlas, UIBox2.FromDimensions(origin, new Vector2(64)));
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        if (_player.LocalEntity is not { } uid || !_entities.TryGetComponent<HumanoidProfileComponent>(uid, out var body))
        {
            _body.Visible = _left.Visible = _right.Visible = false;
            _last = null;
            return;
        }
        var female = body.Sex == Sex.Female;
        _entities.System<SharedAppearanceSystem>().TryGetData<StrikeZone>(uid, DreamFallCombatVisual.Aim, out var zone);
        if (_last == (female, zone))
            return;
        _last = (female, zone);
        var start = female ? 56 : 49;
        _body.Visible = _left.Visible = true;
        _body.Texture = Frame(start);
        var index = zone switch { StrikeZone.Head => 1, StrikeZone.Arms => 3, StrikeZone.Legs => 5, _ => 2 };
        _left.Texture = Frame(start + index);
        _right.Visible = index >= 3;
        if (_right.Visible)
            _right.Texture = Frame(start + index + 1);
        ToolTip = Loc.GetString("dreamfall-aim") + " · " + Loc.GetString("dreamfall-zone-" + zone.ToString().ToLowerInvariant());
    }
}
