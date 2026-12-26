using System;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The bag, a full page (Docs/design/UI_DESIGN.md, Bag; Docs/ui-mockups/bag.html): what is held in one list, in the order chosen at the
// left. A tap on one opens its popup (ItemSources).
public sealed class BagPage : FullPage
{
    Action _coins;
    Action<int, string> _goTo;
    ScrollView _list;
    Button _order;
    Label _caption;
    readonly Label _none = new Label();
    bool _byCount;

    public BagPage(VisualElement root) : base(root)
    {
        Page.styleSheets.Add(Kit.Style("CardViews"));   // the tools at the left
        Page.styleSheets.Add(Kit.Style("BagPage"));
    }

    protected override string Title => L.Text("bag.title");

    // coins: where more are had, wanting for a craft. goTo: to a level on the map, for an item.
    public void Bind(CardCollection cards, CardBattleConfig config, Action coins, Action<int, string> goTo)
    {
        _coins = coins;
        _goTo = goTo;
        Open(cards, config);
        Kit.OpenPage(Page);
    }

    protected override void Make()
    {
        var tools = Box(Page, "page-tools");
        tools.Add(_caption = new Label());
        _order = new Button(() =>
        {
            _byCount = !_byCount;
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
        Page.Add(Kit.CornerBack(Close));
    }

    protected override void Draw()
    {
        _caption.text = L.Text("cards.sort");
        _order.text = L.Text(_byCount ? "bag.byCount" : "cards.defaultOrder");
        var held = Config.items.Where(i => i != null && Cards.Items(i.id) > 0);
        var items = (_byCount ? held.OrderByDescending(i => Cards.Items(i.id)) : held.OrderBy(i => i.tier)).ToList();
        _none.text = items.Count == 0 ? Kit.Lines(L.Text("bag.empty")) : "";
        _list.Clear();
        foreach (var item in items) _list.Add(Cell(item));
    }

    VisualElement Cell(ItemDef item)
    {
        var cell = RewardSlot.Named(item, Cards.Items(item.id).ToString("N0"));
        cell.AddToClassList("bag__cell");
        cell.RegisterCallback<ClickEvent>(_ => Over(new ItemSources(Cards, Config, item.id, _coins, _goTo)));
        return cell;
    }
}
