using System.Numerics;
using Content.Client._DreamFall.Combat;
using Content.Client.Resources;
using Content.Client.UserInterface.Systems.Actions;
using Content.Client.UserInterface.Systems.Crafting;
using Content.Client.UserInterface.Systems.Inventory;
using Content.Shared._DreamFall.Levels;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Ghost.Components;
using Content.Shared.Humanoid;
using Robust.Client.Console;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;

namespace Content.Client._DreamFall.Hud;

public sealed partial class VanderlinPanel : Control
{
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IEntityManager _entities = default!;
    [Dependency] private IClientConsoleHost _console = default!;
    [Dependency] private IResourceCache _resources = default!;
    private readonly BoxContainer _living = new() { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 1 };
    private readonly BoxContainer _ghost = new() { Orientation = BoxContainer.LayoutOrientation.Vertical };
    private readonly TextureRect _frame = new() { Stretch = TextureRect.StretchMode.Scale, CanShrink = true };
    private readonly Button _look;
    private readonly AimDoll _doll = new() { HorizontalAlignment = HAlignment.Center };
    private Control? _hands;
    private float _scale;
    private float _slotSide = 40;
    private readonly ScrollContainer _content = new() { HScrollEnabled = false };
    private readonly GridContainer _gear = new()
    {
        Columns = 3, HSeparationOverride = 1, VSeparationOverride = 1, HorizontalAlignment = HAlignment.Center,
    };

    protected override void EnteredTree()
    {
        base.EnteredTree();
        UserInterfaceManager.GetUIController<InventoryUIController>().SetEquipmentGrid(_gear);
    }

    protected override void ExitedTree()
    {
        UserInterfaceManager.GetUIController<InventoryUIController>().SetEquipmentGrid(null);
        base.ExitedTree();
    }

    private bool? _observer;
    private bool _looking;

    public VanderlinPanel()
    {
        IoCManager.InjectDependencies(this);
        SetWidth = 176;
        AddChild(_frame);
        var content = _content;
        AddChild(content);
        var layers = new Control();
        content.AddChild(layers);
        layers.AddChild(_living);
        layers.AddChild(_ghost);
        _living.AddChild(_doll);
        var icons = new GridContainer { Columns = 4, HorizontalAlignment = HAlignment.Center, HSeparationOverride = 1, VSeparationOverride = 1 };
        _living.AddChild(icons);
        AddIcon(icons, 64, "df-hud-craft", () => UserInterfaceManager.GetUIController<CraftingUIController>().ToggleFromSidePanel());
        AddIcon(icons, 65, "df-hud-skills", () => _console.ExecuteCommand("dfsheet"));
        AddIcon(icons, 67, "df-act-resist", () => Do("resist"));
        AddIcon(icons, 120, "df-act-eyes", () => Trigger("ActionToggleEyes"));
        AddIcon(icons, 37, "df-act-up", () => Do("up"));
        AddIcon(icons, 38, "df-act-run", () => Do("run"));
        AddIcon(icons, 50, "df-act-parry", () => Do("parry"));
        AddIcon(icons, 320, "df-act-combat", () => Do("combat"));
        AddIcon(icons, 36, "df-act-down", () => Do("down"));
        AddIcon(icons, 43, "df-act-sneak", () => Do("sneak"));
        AddIcon(icons, 51, "df-act-dodge", () => Do("dodge"));
        AddIcon(icons, 305, "df-act-feint", () => Do("feint"));
        AddIcon(icons, 269, "df-act-touch", () => Do("touch"));
        AddIcon(icons, 276, "df-act-shove", () => Target("shove"));
        AddIcon(icons, 267, "df-act-grab", () => Target("grab"));
        AddIcon(icons, 278, "df-act-punch", () => Target("punch"));
        AddIcon(icons, 273, "df-act-jump", () => Trigger("DreamFallLeap"));
        AddIcon(icons, 274, "df-act-kick", () => Target("kick"));
        AddIcon(icons, 242, "df-act-catch", () => Do("catch"));
        AddIcon(icons, 245, "df-act-throw", () => Target("throw"));
        AddIcon(icons, 394, "df-act-give", () => Target("give"));
        AddIcon(icons, 279, "df-act-swap", () => Do("swap"));
        AddIcon(icons, 294, "df-hud-actions", () => UserInterfaceManager.GetUIController<ActionUIController>().ToggleWindow());
        AddIcon(icons, 241, "df-act-drop", () => Do("drop"));
        _look = AddLink(_living, "df-level-look", () => _console.ExecuteCommand("dflevel look"));
        _living.AddChild(_gear);
        _ghost.Margin = new Thickness(0, 110, 0, 0);
        AddLink(_ghost, "df-level-up", () => _console.ExecuteCommand("dflevel up"));
        AddLink(_ghost, "df-level-down", () => _console.ExecuteCommand("dflevel down"));
    }

    internal void AttachHands(Control hands)
    {
        _hands = hands;
        hands.Orphan();
        hands.HorizontalAlignment = HAlignment.Center;
        hands.Margin = new Thickness(0, 4, 0, 0);
        _living.AddChild(hands);
    }

    // Size in logical UI units so OS and user zoom are applied only once.
    public static float HudScale(float height, float width) =>
        MathF.Max(0.86f, MathF.Min(height / 620f, width / 930f));

    private void FitToScreen()
    {
        if (Parent == null || Height <= 0 || Parent.Width <= 0)
            return;
        var scale = MathF.Round(HudScale(Height, Parent.Width) * 100) / 100;
        if (_scale != scale)
        {
            _scale = scale;
            SetWidth = MathF.Ceiling(176 * scale);
            _content.Margin = new Thickness(15 * scale, 8 * scale, 15 * scale, 12 * scale);
            _doll.SetSize = new Vector2(MathF.Round(122 * scale));
            _look.MinHeight = 23 * scale;
            _slotSide = MathF.Floor(40 * scale);
            foreach (var (cell, button) in _buttons)
            {
                button.SetSize = new Vector2(MathF.Floor(35 * scale), MathF.Round((cell is 120 or 320 ? 31 : 20) * scale));
                button.Scale = new Vector2(0.55f * scale);
            }
        }
        // Equipment and hands may be rebuilt on possession or species change.
        foreach (var cell in _gear.Children)
        {
            if (cell.SetSize.X != _slotSide)
                cell.SetSize = new Vector2(_slotSide);
            ResizeSlots(cell);
        }
        if (_hands != null)
            ResizeSlots(_hands);
    }

    private void ResizeSlots(Control parent)
    {
        foreach (var child in parent.Children)
        {
            if (child is Content.Client.UserInterface.Controls.SlotControl slot)
            {
                if (slot.SetSize.X != _slotSide)
                    slot.UseCompactLayout(_slotSide);
            }
            else if (child.ChildCount != 0)
                ResizeSlots(child);
        }
    }

    private static Button AddLink(Control parent, string text, Action callback)
    {
        var box = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#10150FEB"),
            BorderColor = Color.FromHex("#424B3C"),
            BorderThickness = new Thickness(1),
        };
        var button = new Button { Text = Loc.GetString(text), StyleBoxOverride = box, MinHeight = 23, MinWidth = 63 };
        button.Label.FontColorOverride = Color.FromHex("#DACDA7");
        button.OnMouseEntered += _ => box.BorderColor = Color.FromHex("#D2BA80");
        button.OnMouseExited += _ => box.BorderColor = Color.FromHex("#424B3C");
        button.OnPressed += _ => callback();
        parent.AddChild(button);
        return button;
    }

    private string? _intent;

    private void Trigger(string prototype)
    {
        Target(null);
        var actions = _entities.System<Content.Client.Actions.ActionsSystem>();
        foreach (var action in actions.GetClientActions())
        {
            if (_entities.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID != prototype)
                continue;
            actions.TriggerAction(action);
            return;
        }
    }

    private void Do(string mode)
    {
        Target(null);
        _console.ExecuteCommand("dfhud " + mode);
    }

    private void Target(string? mode)
    {
        _intent = _intent == mode ? null : mode;
        foreach (var (cell, button) in _buttons)
        {
            var selected = cell switch
            {
                245 => "throw", 267 => "grab", 276 => "shove", 278 => "punch",
                274 => "kick", 394 => "give", _ => "",
            };
            button.ModulateSelfOverride = selected == _intent ? new Color(2f, 1.6f, 1f) : Color.White;
        }
    }

    internal string? TakeIntent()
    {
        var intent = _intent;
        Target(null);
        return intent;
    }

    private readonly Dictionary<int, TextureButton> _buttons = new();
    private readonly Dictionary<int, Texture> _cells = new();
    private float _sync;

    private Texture Icon(int cell)
    {
        if (_cells.TryGetValue(cell, out var texture))
            return texture;

        var atlas = _resources.GetTexture("/Textures/_DreamFall/Vanderlin/roguehud.png");
        var pos = new Vector2(cell % 20, cell / 20) * 32;
        // BYOND stacks two 32 x 16 controls in one tile. Preserve only the visible half.
        var full = cell is >= 78 and <= 144 or >= 320 and <= 323 or 305 or 313;
        if (!full && cell is not (64 or >= 37 and <= 42 or 50 or >= 52 and <= 57 or >= 242 and <= 247))
            pos.Y += 16;
        return _cells[cell] = new AtlasTexture(atlas, UIBox2.FromDimensions(pos, new Vector2(32, full ? 32 : 16)));
    }

    private void AddIcon(Control parent, int cell, string hint, Action callback)
    {
        var button = new TextureButton
        {
            SetSize = new Vector2(35, cell is 120 or 320 ? 31 : 20),
            Scale = new Vector2(0.55f),
            TextureNormal = Icon(cell),
            ToolTip = Loc.GetString(hint),
            VerticalAlignment = VAlignment.Center,
        };
        button.OnPressed += _ => callback();
        button.OnMouseEntered += _ => button.Modulate = new Color(1.6f, 1.5f, 1.25f);
        button.OnMouseExited += _ => button.Modulate = Color.White;
        _buttons.Add(cell, button);
        parent.AddChild(button);
    }

    private bool _closed;
    private bool _fighting;
    private readonly Dictionary<int, (int Start, float Time)> _phases = new();

    // Frame delays from roguehud.dmi, in BYOND deciseconds.
    private static readonly float[] Sprint = [1.5f, 1, 1.5f, 1];
    private static readonly float[] Sneak = [5, 1, 1, 1, 1, 1];
    private static readonly float[] Defence = [2, 1, 1, 1, 1, 1];
    private static readonly float[] ClosedEye = [20, 1, 1, 1, 1, 10, 1, 1, 1, 1];
    private static readonly float[] OpenEye = [50, .1f, .1f, .1f, .1f, .1f, .1f, .1f, .1f, .1f, .1f, .1f, .1f,
        .1f, .1f, .1f, .1f, .1f, .1f, .1f, .1f, .1f, .1f, .1f, .1f];
    private static readonly float[] Combat = [1, 1, 1, 1];
    private static readonly float[] Flash = [1, 1];

    private void Animate(EntityUid uid, float dt)
    {
        _entities.TryGetComponent<Content.Shared._DreamFall.Combat.DreamFallStanceComponent>(uid, out var stance);
        Cycle(120, _closed ? 78 : 120, _closed ? ClosedEye : OpenEye, dt);
        Cycle(38, 39, stance?.Pace == "run" ? Sprint : null, dt);
        Cycle(43, 44, stance?.Pace == "sneak" ? Sneak : null, dt);
        Cycle(50, 52, stance?.Guard == "parry" ? Defence : null, dt);
        Cycle(51, 58, stance?.Guard == "dodge" ? Defence : null, dt);
        Cycle(320, 321, _fighting ? Combat : null, dt);
        Cycle(245, 246, _intent == "throw" ? Flash : null, dt);
        Cycle(242, 243, _fighting ? Flash : null, dt);
        _buttons[305].TextureNormal = Icon(stance?.Feint == true ? 313 : 305);
    }

    private void Cycle(int key, int first, float[]? delays, float dt)
    {
        var cell = key;
        if (delays != null)
        {
            var phase = _phases.GetValueOrDefault(key);
            var elapsed = phase.Start == first ? phase.Time + dt * 10f : 0f;
            var length = 0f;
            foreach (var delay in delays)
                length += delay;
            elapsed %= length;
            _phases[key] = (first, elapsed);
            var index = 0;
            while (index < delays.Length - 1 && elapsed >= delays[index])
                elapsed -= delays[index++];
            cell = first + (first == 321 && index == 3 ? 1 : index);
        }
        else
            _phases.Remove(key);
        var texture = Icon(cell);
        if (_buttons[key].TextureNormal != texture)
            _buttons[key].TextureNormal = texture;
    }

    private void SyncActions()
    {
        var closed = false;
        var fighting = false;
        var actions = _entities.System<Content.Client.Actions.ActionsSystem>();
        foreach (var action in actions.GetClientActions())
        {
            if (!action.Comp.Toggled)
                continue;
            switch (_entities.GetComponent<MetaDataComponent>(action.Owner).EntityPrototype?.ID)
            {
                case "ActionToggleEyes": closed = true; break;
                case "ActionCombatModeToggle": fighting = true; break;
            }
        }
        _closed = closed;
        _fighting = fighting;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        var player = _player.LocalEntity;
        FitToScreen();
        var observer = player is { } uid && _entities.HasComponent<GhostComponent>(uid);
        if (_observer != observer)
        {
            _observer = observer;
            var name = observer ? "dead" : "human";
            _frame.Texture = _resources.GetTexture($"/Textures/_DreamFall/Vanderlin/side_{name}.png");
        }
        if (player is { } actorUid && !observer)
            Animate(actorUid, args.DeltaSeconds);
        _sync -= args.DeltaSeconds;
        if (!observer && player != null && _sync <= 0)
        {
            _sync = 0.1f;
            SyncActions();
        }
        if (observer && _intent != null)
            Target(null);
        _ghost.Visible = observer;
        _living.Visible = !observer && player is { } mob && _entities.HasComponent<HumanoidProfileComponent>(mob);
        var looking = player is { } actor && _entities.HasComponent<DreamFallLookingUpComponent>(actor);
        if (looking != _looking)
        {
            _looking = looking;
            _look.Text = Loc.GetString(looking ? "df-level-reset" : "df-level-look");
        }
    }
}

public sealed partial class VanderlinStatus : BoxContainer
{
    [Dependency] private IEntityManager _entities = default!;
    [Dependency] private IPlayerManager _player = default!;
    private readonly Label _damage = new() { FontColorOverride = Color.FromHex("#E89580") };
    private readonly Label _stamina = new() { FontColorOverride = Color.FromHex("#B9CA8D") };
    private float _delay;

    public VanderlinStatus()
    {
        IoCManager.InjectDependencies(this);
        Orientation = LayoutOrientation.Vertical;
        HorizontalAlignment = HAlignment.Center;
        AddChild(_damage);
        AddChild(_stamina);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        _delay -= args.DeltaSeconds;
        if (_delay > 0)
            return;
        _delay = 0.25f;
        _damage.Visible = _stamina.Visible = false;
        if (_player.LocalEntity is not { } uid || _entities.HasComponent<GhostComponent>(uid))
            return;
        if (_entities.TryGetComponent<DamageableComponent>(uid, out var damage))
        {
            _damage.Visible = true;
            var value = _entities.System<DamageableSystem>().GetTotalDamage((uid, damage));
            _damage.Text = Loc.GetString("df-hud-injury", ("value", (int)value));
        }
        if (_entities.TryGetComponent<StaminaComponent>(uid, out var stamina))
        {
            _stamina.Visible = true;
            var value = 100 - (int)(100 * stamina.StaminaDamage / Math.Max(1f, stamina.CritThreshold));
            _stamina.Text = Loc.GetString("df-hud-energy", ("value", Math.Clamp(value, 0, 100)));
        }
    }
}
