using System.Linq;
using System.Numerics;
using Content.Client.UserInterface.Controls;
using Content.Shared._DreamFall.Crafting;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client._DreamFall.Hud;

public sealed partial class VanderlinRecipeBook : FancyWindow
{
    private sealed record Entry(string Place, string Input, string Output, string Tip);
    private readonly List<Entry> _entries = new();
    private readonly Stack<Entry> _history = new();
    private readonly BoxContainer _results = new() { Orientation = BoxContainer.LayoutOrientation.Vertical };
    private readonly BoxContainer _detail = new() { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 6 };
    private readonly LineEdit _search = new() { HorizontalExpand = true };
    private Entry? _selected;
    public event Action? OpenConstruction;

    public VanderlinRecipeBook()
    {
        Title = Loc.GetString("df-recipes");
        SetSize = new Vector2(610, 405);
        var prototypes = IoCManager.Resolve<IPrototypeManager>();
        var entities = IoCManager.Resolve<IEntityManager>();
        string Display(string id) => prototypes.TryIndex<EntityPrototype>(id, out var entity) ? entity.Name : id;
        void Add(string place, string input, string output, string tip)
        {
            _entries.Add(new Entry(Display(place), Display(input), Display(output), Loc.GetString(tip)));
        }

        foreach (var proto in prototypes.EnumeratePrototypes<EntityPrototype>())
        {
            if (proto.Abstract || !proto.ID.StartsWith("DreamFall", StringComparison.Ordinal) ||
                !proto.Components.TryGetComponent<DreamFallWorkshopComponent>(entities.ComponentFactory, out var workshop))
                continue;
            foreach (var (material, product) in workshop.Recipes)
                Add(proto.ID, material, product.Id, "df-recipe-bench");
        }
        foreach (var (input, meal) in DreamFallRecipes.Meals)
            Add("DreamFallHearth", input, meal.Id, "df-recipe-hearth");
        Add("DreamFallForge", "SteelOre1", DreamFallRecipes.Steel.Id, "df-recipe-forge");
        Add("DreamFallForge", DreamFallRecipes.Steel.Id, DreamFallRecipes.Dagger.Id, "df-recipe-forge");
        _entries.Sort((a, b) => string.Compare(a.Output, b.Output, StringComparison.CurrentCultureIgnoreCase));

        var content = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, Margin = new Thickness(8) };
        ContentsContainer.AddChild(content);
        var toolbar = new BoxContainer();
        toolbar.AddChild(new Label { Text = Loc.GetString("df-recipe-search") });
        toolbar.AddChild(_search);
        var construction = new Button { Text = Loc.GetString("df-recipe-build") };
        construction.OnPressed += _ => OpenConstruction?.Invoke();
        toolbar.AddChild(construction);
        content.AddChild(toolbar);
        var pages = new BoxContainer { VerticalExpand = true, SeparationOverride = 14 };
        var scroll = new ScrollContainer { HScrollEnabled = false, SetWidth = 265 };
        scroll.AddChild(_results);
        pages.AddChild(scroll);
        var right = new ScrollContainer { HorizontalExpand = true, HScrollEnabled = false };
        right.AddChild(_detail);
        pages.AddChild(right);
        content.AddChild(pages);
        _search.OnTextChanged += args => Filter(args.Text);
        Filter("");
    }

    private void Filter(string text)
    {
        _results.RemoveAllChildren();
        var items = _entries.Where(r => (r.Output + " " + r.Input + " " + r.Place)
            .Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();
        foreach (var entry in items)
        {
            var button = new Button { Text = entry.Output, ToolTip = entry.Place + " · " + entry.Input, ClipText = true };
            button.OnPressed += _ => ShowDetail(entry);
            _results.AddChild(button);
        }
        _history.Clear();
        _selected = null;
        _detail.RemoveAllChildren();
        if (items.Count > 0)
            ShowDetail(items[0]);
        else
            _detail.AddChild(new Label { Text = Loc.GetString("df-recipe-empty") });
    }

    private void ShowDetail(Entry entry, bool record = true)
    {
        if (record && _selected != null && entry != _selected)
            _history.Push(_selected);
        _selected = entry;
        _detail.RemoveAllChildren();
        void LabelLine(string value)
        {
            var label = new RichTextLabel();
            label.SetMessage(value);
            _detail.AddChild(label);
        }
        if (_history.Count > 0)
        {
            var back = new Button { Text = Loc.GetString("df-recipe-back") };
            back.OnPressed += _ => ShowDetail(_history.Pop(), false);
            _detail.AddChild(back);
        }
        LabelLine(entry.Output);
        LabelLine(Loc.GetString("df-recipe-place", ("name", entry.Place)));
        LabelLine(Loc.GetString("df-recipe-input", ("name", entry.Input)));
        LabelLine(entry.Tip);
        foreach (var link in _entries.Where(r => r.Output == entry.Input && r != entry))
        {
            var next = new Button { Text = link.Output, ToolTip = link.Place, ClipText = true };
            next.OnPressed += _ => ShowDetail(link);
            _detail.AddChild(next);
        }
    }
}
