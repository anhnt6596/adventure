using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The bag, a full page (Docs/design/UI_DESIGN.md, Bag; Docs/ui-mockups/bag.html): what is held in one list, in the order chosen at the
// left, and all about the one picked at the right, which stands still while the list scrolls.
public sealed class BagPage : FullPage
{
    const int Places = 2;   // the levels shown that drop it

    Action _coins;
    Action<int, string> _goTo;
    ScrollView _list;
    VisualElement _about;
    Button _order;
    Label _caption;
    readonly Label _none = new Label();
    readonly Dictionary<string, VisualElement> _cells = new Dictionary<string, VisualElement>();
    bool _byCount;
    string _picked;

    public BagPage(VisualElement root) : base(root)
    {
        Page.styleSheets.Add(Kit.Style("CardViews"));   // the tools at the left
        Page.styleSheets.Add(Kit.Style("StageMap"));    // the chapters' stamps
        Page.styleSheets.Add(Kit.Style("BagPage"));
    }

    protected override string Title => L.Text("bag.title");

    // coins: where more are had, wanting for a craft. goTo: to a level on the map, for an item.
    public void Bind(CardCollection cards, CardBattleConfig config, Action coins, Action<int, string> goTo)
    {
        _coins = coins;
        _goTo = goTo;
        if (_picked != null && cards.Items(_picked) == 0) _picked = null;
        Open(cards, config, again: _picked == null);
        Kit.OpenPage(Page);
    }

    protected override void Make()
    {
        var tools = Box(Page, "page-tools");
        tools.Add(_caption = new Label());
        _order = new Button(() =>
        {
            _byCount = !_byCount;
            _picked = null;
            Redraw();
            _list.scrollOffset = Vector2.zero;
        });
        _order.AddToClassList("page-tool");
        Kit.Dress(_order, Kit.Role.Blue, Kit.Size.Icon);
        tools.Add(_order);

        _list = new ScrollView();
        _list.AddToClassList("bag__list");
        Kit.Swipe(_list);
        Page.Add(_list);
        _none.AddToClassList("bag__none");
        _none.AddToClassList("body-text");
        Page.Add(_none);
        _about = Box(Page, "bag__about");
        Page.Add(Kit.CornerBack(Close));
    }

    protected override void Draw()
    {
        _caption.text = L.Text("cards.sort");
        _order.text = L.Text(_byCount ? "bag.byCount" : "cards.defaultOrder");
        var held = Config.items.Where(i => i != null && Cards.Items(i.id) > 0);
        var items = (_byCount ? held.OrderByDescending(i => Cards.Items(i.id)) : held.OrderBy(i => i.tier)).ToList();
        _none.text = items.Count == 0 ? Kit.Lines(L.Text("bag.empty")) : "";
        _cells.Clear();
        _list.Clear();
        foreach (var item in items) _list.Add(Cell(item));
        if (_picked == null && items.Count > 0) _picked = items[0].id;
        Pick(_picked);
    }

    VisualElement Cell(ItemDef item)
    {
        var cell = new VisualElement();
        cell.AddToClassList("bag__cell");
        cell.Add(RewardSlot.Named(item, Cards.Items(item.id).ToString("N0")));
        cell.RegisterCallback<ClickEvent>(_ => Pick(item.id));
        _cells[item.id] = cell;
        return cell;
    }

    void Pick(string id)
    {
        _picked = id;
        foreach (var (item, cell) in _cells) cell.EnableInClassList("bag__cell--picked", item == id);
        _about.Clear();
        var picked = id == null ? null : Cards.Item(id);
        _about.style.display = picked == null ? DisplayStyle.None : DisplayStyle.Flex;
        if (picked != null) About(picked);
    }

    void About(ItemDef item)
    {
        var top = Box(_about, "bag__top");
        top.Add(RewardSlot.Named(item));
        var words = Box(top, "bag__words");
        Line(words, "bag__name", CardFace.ItemName(item.id, item.displayName));
        Line(words, "body-text", L.Text("bag.held", Cards.Items(item.id)));
        Line(words, "body-text", L.Text("bag.stats"));
        Line(words, "body-text", $"+{Mathf.RoundToInt(item.stats * 100f)}%").AddToClassList("bag__gain");

        Line(_about, "bag__label", L.Text("bag.wanted"));
        var wanting = Cards.CardOrder(Cards.Wanting(item.id)).ToList();
        if (wanting.Count == 0) Line(_about, "body-text", L.Text("bag.unwanted"));
        else
        {
            var row = new ScrollView(ScrollViewMode.Horizontal);
            row.AddToClassList("bag__wanting");
            Kit.Swipe(row);
            _about.Add(row);
            foreach (var card in wanting) row.Add(Face(card, wanting));
        }

        bool made = item.recipe != null && item.recipe.Length > 0;
        var levels = Config.LevelsDropping(item.id);
        var open = levels.Where(Cards.LevelOpen).ToList();
        if (open.Count > 0)
        {
            Line(_about, "bag__label", L.Text("cards.dropHere"));
            foreach (int level in Enumerable.Reverse(open).Take(made ? 1 : Places)) _about.Add(Place(level, item.id));
        }
        else if (levels.Count > 0) Line(_about, "body-text", L.Text("cards.dropLater", Config.LevelCode(levels[0])));
        else if (!made) Line(_about, "body-text", L.Text("cards.noDrop"));
        if (made) Recipe(item);
    }

    // A tap opens the card on its gear, where the item goes in.
    VisualElement Face(CardDef card, List<CardDef> all)
    {
        var face = new Button(() => _uiSystem.Show<CardPopup>().Bind(card, Cards, Config, all, TipKind.Equip));
        face.RemoveFromClassList(Button.ussClassName);
        face.AddToClassList("bag__face");
        face.style.backgroundImage = CardPortrait.For(card);
        return face;
    }

    VisualElement Place(int level, string item)
    {
        var place = new VisualElement();
        place.AddToClassList("bag__place");
        Box(place, "bag__stamp").Add(new ChapterStamp(Config.chapters[Mathf.Clamp(Config.ChapterOf(level), 0, Config.chapters.Length - 1)]));
        Line(place, "bag__code", Config.LevelCode(level));
        place.Add(Kit.Button(L.Text("cards.goStage"), Kit.Role.Blue, Kit.Size.Medium, () => _goTo(level, item)));
        return place;
    }

    void Recipe(ItemDef item)
    {
        Line(_about, "bag__label", L.Text("cards.recipe"));
        var row = Box(_about, "bag__parts");
        foreach (var part in item.recipe)
        {
            if (Cards.Item(part.item) is not ItemDef of) continue;
            var slot = RewardSlot.Named(of, $"{Cards.Items(part.item)}/{part.count}");
            slot.EnableInClassList("bag__part--short", Cards.Items(part.item) < part.count);
            slot.RegisterCallback<ClickEvent>(_ => Pick(part.item));
            row.Add(slot);
        }
        row.Add(ItemSources.CraftButton(Cards, item, _coins));
    }

    static Label Line(VisualElement parent, string cls, string text)
    {
        var line = new Label(text) { pickingMode = PickingMode.Ignore };
        line.AddToClassList(cls);
        parent.Add(line);
        return line;
    }
}
