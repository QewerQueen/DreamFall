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

/// <summary>Interactive combat doll. The 64px source atlas contains twelve columns.</summary>
public sealed partial class AimDoll : Control
{
    [Dependency] private IClientConsoleHost _console = default!;
    [Dependency] private IEntityManager _entities = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IResourceCache _resources = default!;

    private readonly TextureRect _body = new();
    private readonly TextureRect _left = new();
    private readonly TextureRect _right = new();
    private readonly Dictionary<int, Texture> _frames = new();
    private readonly TargetMarker _marker = new() { MouseFilter = MouseFilterMode.Ignore };
    private (bool, StrikeZone)? _last;
    private EntityUid? _actor;
    private float _preview;
    private StrikeZone _pending;

    private sealed partial class TargetMarker : Control
    {
        public StrikeZone Zone;

        protected override void Draw(DrawingHandleScreen handle)
        {
            var point = Zone switch
            {
                StrikeZone.Head => new Vector2(32, 18),
                StrikeZone.LeftArm => new Vector2(45, 35),
                StrikeZone.RightArm => new Vector2(19, 35),
                StrikeZone.LeftLeg => new Vector2(39, 52),
                StrikeZone.RightLeg => new Vector2(25, 52),
                StrikeZone.Legs => new Vector2(32, 52),
                _ => new Vector2(32, 31),
            };
            var scale = Size * UIScale / 64f;
            var center = point * scale;
            var radius = 3.75f * scale.X;
            handle.DrawCircle(center, radius + 1, Color.Black, false);
            handle.DrawCircle(center, radius, Color.FromHex("#FFD078"), false);
            handle.DrawCircle(center, radius * 0.55f, Color.FromHex("#E65539"));
        }
    }

    public AimDoll()
    {
        IoCManager.InjectDependencies(this);
        SetSize = new Vector2(96);
        VerticalAlignment = VAlignment.Bottom;
        MouseFilter = MouseFilterMode.Stop;
        foreach (var rect in new[] { _body, _left, _right })
        {
            rect.MouseFilter = MouseFilterMode.Ignore;
            rect.CanShrink = true;
            rect.Stretch = TextureRect.StretchMode.Scale;
            AddChild(rect);
        }
        AddChild(_marker);
        OnKeyBindDown += args =>
        {
            if (args.Function != EngineKeyFunctions.UIClick || Width <= 0 || Height <= 0)
                return;
            var x = 1 + (int)(64 * args.RelativePosition.X / Width);
            var y = 64 - (int)(64 * args.RelativePosition.Y / Height);
            var zone = Pick(x, y);
            if (zone == null)
                return;
            _pending = zone.Value;
            _preview = 0.5f;
            _console.ExecuteCommand("dfcombat " + zone.Value);
            args.Handle();
        };
    }

    public static StrikeZone? Pick(int x, int y)
    {
        if (y is >= 40 and <= 52 && x is >= 26 and <= 40)
            return StrikeZone.Head;
        if (y is >= 1 and <= 15 && x is >= 18 and <= 49)
            return x < 33 ? StrikeZone.RightLeg : StrikeZone.LeftLeg;
        if (y is >= 16 and <= 39 && (x is >= 12 and <= 25 || x is >= 41 and <= 54))
            return x < 32 ? StrikeZone.RightArm : StrikeZone.LeftArm;
        if (y is >= 20 and <= 39 && x is >= 26 and <= 40)
            return StrikeZone.Torso;
        if (y is >= 2 and <= 20 && x is >= 22 and <= 44)
            return x < 33 ? StrikeZone.RightLeg : StrikeZone.LeftLeg;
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
            _actor = null;
            _marker.Visible = _body.Visible = _left.Visible = _right.Visible = false;
            _last = null;
            return;
        }
        var female = body.Sex == Sex.Female;
        if (_actor != uid)
        {
            _actor = uid;
            _preview = 0f;
        }
        var zone = _entities.TryGetComponent<DreamFallStanceComponent>(uid, out var stance)
            ? stance.Aim : StrikeZone.Torso;
        _preview -= args.DeltaSeconds;
        if (zone == _pending)
            _preview = 0f;
        if (_preview > 0)
            zone = _pending;
        _marker.Visible = true;
        _marker.Zone = zone;
        if (_last == (female, zone))
            return;
        _last = (female, zone);
        var start = female ? 56 : 49;
        _body.Visible = _left.Visible = true;
        _body.Texture = Frame(start);
        var index = zone switch
        {
            StrikeZone.Head => 1,
            StrikeZone.Arms or StrikeZone.RightArm => 3,
            StrikeZone.LeftArm => 4,
            StrikeZone.Legs or StrikeZone.RightLeg => 5,
            StrikeZone.LeftLeg => 6,
            _ => 2,
        };
        _left.Modulate = _right.Modulate = new Color(3.8f, 2.1f, 1.1f);
        _left.Texture = Frame(start + index);
        _right.Visible = zone is StrikeZone.Arms or StrikeZone.Legs;
        if (_right.Visible)
            _right.Texture = Frame(start + index + 1);
        ToolTip = Loc.GetString("dreamfall-aim") + " · " + Loc.GetString("dreamfall-zone-" + zone.ToString().ToLowerInvariant());
    }
}
