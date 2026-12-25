using System;
using System.Linq;
using Core.UI;
using UnityEngine.UIElements;

// The items the player holds, the lowest first, each with its name and how many. A tap tells where it is found.
public sealed class BagPopup : VisualElement
{
    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly Func<string, VisualElement> _open;
    readonly VisualElement _body;

    // open: what a tap on an item shows, laid over the bag.
    public BagPopup(CardCollection cards, CardBattleConfig config, Func<string, VisualElement> open)
    {
        _cards = cards;
        _config = config;
        _open = open;
        styleSheets.Add(Kit.Style("BagPopup"));
        AddToClassList("bag");
        _body = new VisualElement();
        _body.AddToClassList("bag__body");
        var overlay = Kit.Popup(L.Text("bag.title"), _body, RemoveFromHierarchy);
        Add(overlay);
        overlay.RegisterCallback<ClickEvent>(e => { if (e.target == overlay) RemoveFromHierarchy(); });
        focusable = true;
        RegisterCallback<NavigationCancelEvent>(e => { RemoveFromHierarchy(); e.StopPropagation(); });
        RegisterCallback<AttachToPanelEvent>(_ => { _cards.Changed += Fill; Fill(); Focus(); });
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Fill);
    }

    void Fill()
    {
        _body.Clear();
        var held = _config.items.Where(i => i != null && _cards.Items(i.id) > 0).OrderBy(i => i.tier).ToList();
        if (held.Count == 0)
        {
            var none = new Label(Kit.Lines(L.Text("bag.empty")));
            none.AddToClassList("bag__empty");
            none.AddToClassList("body-text");
            _body.Add(none);
            return;
        }
        var list = new ScrollView();
        list.AddToClassList("bag__list");
        Kit.Swipe(list);
        _body.Add(list);
        foreach (var item in held) list.Add(Cell(item));
    }

    VisualElement Cell(ItemDef item)
    {
        var cell = new VisualElement();
        cell.AddToClassList("bag__item");
        var slot = RewardSlot.Of(item, _cards.Items(item.id));
        slot.AddToClassList("bag__item--tier" + item.tier);
        cell.Add(slot);
        var name = new Label(slot.Title) { pickingMode = PickingMode.Ignore };
        name.AddToClassList("bag__name");
        cell.Add(name);
        cell.RegisterCallback<ClickEvent>(_ => Add(_open(item.id)));
        return cell;
    }
}
