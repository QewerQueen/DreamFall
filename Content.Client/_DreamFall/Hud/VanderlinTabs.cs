using Robust.Client.Console;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._DreamFall.Hud;

public sealed partial class VanderlinTabs : BoxContainer
{
    [Dependency] private IClientConsoleHost _console = default!;
    [Dependency] private IPlayerManager _player = default!;
    public event Action<bool>? OptionsChanged;
    private readonly BoxContainer _head = new() { SeparationOverride = 1 };
    private readonly Control _body = new()
    {
        MinHeight = 126, VerticalAlignment = VAlignment.Top, HorizontalExpand = true, RectClipContent = true,
    };
    private readonly List<Control> _pages = new();
    private readonly List<StyleBoxFlat> _styles = new();
    private readonly LineEdit _note = new();
    private readonly BoxContainer _notes = new() { Orientation = LayoutOrientation.Vertical };
    private EntityUid? _owner;

    public VanderlinTabs()
    {
        IoCManager.InjectDependencies(this);
        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 1;
        _head.MinHeight = 24;
        AddChild(_head);
        AddChild(_body);
        var stats = new BoxContainer { Orientation = LayoutOrientation.Vertical };
        stats.AddChild(new VanderlinJournal());
        stats.AddChild(new VanderlinStatus());
        stats.AddChild(Link("df-hud-skills", () => _console.ExecuteCommand("dfsheet")));
        Page("df-tab-stats", stats);
        var emotes = new GridContainer { Columns = 3, HSeparationOverride = 2, VSeparationOverride = 0 };
        foreach (var id in new[] { "sigh", "nod", "grumble", "yawn", "smile", "blush", "pray", "shake", "cry",
                     "laugh", "wink", "bow", "whistle", "hum", "hug", "wave", "frown", "clap", "shrug", "cough", "giggle" })
        {
            emotes.AddChild(Link("df-emote-" + id, () =>
            {
                var message = CommandParsing.Escape(Loc.GetString("df-gesture-" + id));
                _console.ExecuteCommand($"me \"{message}\"");
            }));
        }
        Page("df-tab-emotes", emotes);
        var memory = new BoxContainer { Orientation = LayoutOrientation.Vertical };
        memory.AddChild(new Label { Text = Loc.GetString("df-note-info"), ClipText = true });
        memory.AddChild(_note);
        memory.AddChild(_notes);
        _note.OnTextEntered += _ =>
        {
            if (_note.Text.Trim() is not { Length: > 0 } text || _owner == null)
                return;
            var line = new RichTextLabel();
            line.SetMessage(text);
            _notes.AddChild(line);
            _note.Text = string.Empty;
        };
        Page("df-tab-memory", memory);
        Page("df-tab-options", new Control());
        SelectPage(0);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        if (Parent is { Height: > 0 } container)
        {
            var desired = MathF.Max(126, MathF.Round(container.Height * 0.18f));
            if (_body.MinHeight != desired)
                _body.MinHeight = desired;
        }
        if (_owner == _player.LocalEntity)
            return;
        _owner = _player.LocalEntity;
        _notes.RemoveAllChildren();
        _note.Text = string.Empty;
    }

    private static Button Link(string key, Action action)
    {
        var style = new StyleBoxFlat(Color.Black);
        var button = new Button { Text = Loc.GetString(key), StyleBoxOverride = style, HorizontalExpand = true };
        button.Label.FontColorOverride = Color.FromHex("#C9C3B9");
        button.OnMouseEntered += _ => button.Label.FontColorOverride = Color.White;
        button.OnMouseExited += _ => button.Label.FontColorOverride = Color.FromHex("#C9C3B9");
        button.OnPressed += _ => action();
        return button;
    }

    private void Page(string key, Control page)
    {
        var index = _pages.Count;
        var button = Link(key, () => SelectPage(index));
        var style = new StyleBoxFlat(Color.Black) { BorderThickness = new Thickness(1), BorderColor = Color.FromHex("#474743") };
        button.StyleBoxOverride = style;
        _styles.Add(style);
        _head.AddChild(button);
        if (index != 3)
        {
            var scroll = new ScrollContainer { HScrollEnabled = false };
            scroll.AddChild(page);
            page = scroll;
        }
        _pages.Add(page);
        _body.AddChild(page);
    }

    private void SelectPage(int index)
    {
        for (var i = 0; i < _pages.Count; i++)
            _pages[i].Visible = i == index;
        _body.Visible = index != 3;
        OptionsChanged?.Invoke(!_body.Visible);
        for (var i = 0; i < _styles.Count; i++)
            _styles[i].BorderColor = i == index ? Color.White : Color.FromHex("#474743");
    }
}
