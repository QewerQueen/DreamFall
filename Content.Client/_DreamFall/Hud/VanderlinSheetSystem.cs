using Content.Client.Resources;
using Content.Client.UserInterface.Controls;
using Content.Shared._DreamFall.Combat;
using Robust.Client.Console;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._DreamFall.Hud;

public sealed partial class VanderlinSheetSystem : EntitySystem
{
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IResourceCache _cache = default!;
    [Dependency] private IClientConsoleHost _console = default!;
    private FancyWindow? _window;
    private EntityUid? _subject;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<DreamFallSheetEvent>(Show);
    }

    private void Show(DreamFallSheetEvent sheet)
    {
        if (_players.LocalEntity is not { } actor || GetNetEntity(actor) != sheet.Actor)
            return;
        _subject = actor;
        _window ??= new FancyWindow { Title = Loc.GetString("df-hud-skills"), MinWidth = 290 };
        _window.ContentsContainer.RemoveAllChildren();
        var style = new StyleBoxTexture { Texture = _cache.GetTexture("/Textures/_DreamFall/Vanderlin/menu_background.png") };
        style.SetPatchMargin(StyleBox.Margin.All, 12);
        var frame = new PanelContainer { PanelOverride = style };
        var list = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, Margin = new Thickness(12), SeparationOverride = 6 };
        var scroll = new ScrollContainer { HScrollEnabled = false, MaxHeight = 495 };
        scroll.AddChild(list);
        frame.AddChild(scroll);
        _window.ContentsContainer.AddChild(frame);
        void Line(string text, string color = "#D3CEB5") =>
            list.AddChild(new Label { Text = text, FontColorOverride = Color.FromHex(color) });
        Line(Name(actor), "#EAC377");
        Line(Loc.GetString("df-sheet-attributes", ("strength", sheet.Strength), ("endurance", sheet.Endurance)));
        Line(Loc.GetString("df-sheet-practice", ("skill", sheet.Skill), ("practice", sheet.Practice)));
        foreach (var row in sheet.Training)
            Line(row);
        Line(Loc.GetString("df-sheet-wounds"), "#EAC377");
        Line(sheet.Blood, "#E79982");
        foreach (var line in sheet.Injuries)
            Line(line, "#DE715C");
        foreach (var zone in Enum.GetValues<StrikeZone>())
        {
            var value = (int)MathF.Round(sheet.Cuts[(int)zone]);
            if (value == 0 && zone is StrikeZone.Arms or StrikeZone.Legs)
                continue;
            Line(Loc.GetString("dreamfall-zone-" + zone.ToString().ToLowerInvariant()) + "   " + value,
                value > 0 ? "#E79982" : "#B6C59F");
        }
        Line(Loc.GetString("df-sheet-impact", ("value", (int)MathF.Round(sheet.Impact))));
        if (sheet.Fracture)
            Line(Loc.GetString("df-sheet-fracture"), "#DE715C");
        var refresh = new Button { Text = Loc.GetString("df-sheet-refresh") };
        refresh.OnPressed += _ => _console.ExecuteCommand("dfsheet");
        list.AddChild(refresh);
        if (!_window.IsOpen)
            _window.OpenCentered();
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);
        if (_window is { IsOpen: true } && _players.LocalEntity != _subject)
            _window.Close();
    }

    public override void Shutdown()
    {
        _window?.Close();
        _window = null;
        base.Shutdown();
    }
}

public sealed partial class VanderlinJournal : BoxContainer
{
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IEntityManager _entities = default!;
    private readonly Label _name = new() { ClipText = true, HorizontalExpand = true, FontColorOverride = Color.FromHex("#D7CA98") };
    private readonly Label _floor = new() { FontColorOverride = Color.FromHex("#B6C59F") };
    private float _delay;

    public VanderlinJournal()
    {
        IoCManager.InjectDependencies(this);
        AddChild(_name);
        AddChild(_floor);
    }

    protected override void FrameUpdate(Robust.Shared.Timing.FrameEventArgs args)
    {
        base.FrameUpdate(args);
        _delay -= args.DeltaSeconds;
        if (_delay > 0)
            return;
        _delay = 0.25f;
        _name.Text = _floor.Text = string.Empty;
        if (_players.LocalEntity is not { } uid || !_entities.TryGetComponent<MetaDataComponent>(uid, out var meta))
            return;
        _name.Text = meta.EntityName;
        if (_entities.TryGetComponent<TransformComponent>(uid, out var xform) &&
            xform.MapUid is { } map &&
            _entities.TryGetComponent<Content.Shared._DreamFall.Levels.DreamFallPlaneComponent>(map, out var plane))
            _floor.Text = Loc.GetString("df-level-number", ("level", plane.Height));
    }
}
