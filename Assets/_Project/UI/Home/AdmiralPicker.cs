using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The admiral taken into battle, and under him those staying home: a tap on one of them has him go instead. Kept at once, no confirming.
public sealed class AdmiralPicker : VisualElement
{
    const float SeatZoom = 1f, HomeZoom = .72f;

    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly VisualElement _body = new VisualElement();

    public AdmiralPicker(CardCollection cards, CardBattleConfig config)
    {
        _cards = cards;
        _config = config;
        styleSheets.Add(Kit.Style("CardViews"));
        styleSheets.Add(Kit.Style("AdmiralPicker"));
        AddToClassList("admirals");
        _body.AddToClassList("admirals__body");
        var overlay = Kit.Popup(L.Text("admirals.pick"), _body, RemoveFromHierarchy);
        overlay.RegisterCallback<ClickEvent>(e => { if (e.target == overlay) RemoveFromHierarchy(); });
        Add(overlay);
        focusable = true;
        RegisterCallback<KeyDownEvent>(e =>
        {
            if (e.keyCode == KeyCode.Escape) { e.StopPropagation(); RemoveFromHierarchy(); }
        });
        RegisterCallback<AttachToPanelEvent>(_ => { _cards.Changed += Build; Build(); Focus(); });
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Build);
    }

    void Build()
    {
        _body.Clear();
        var mine = _config.deck.Where(c => c != null && c.kind == CardKind.Admiral && _cards.Owns(c.id)).ToList();
        var seat = Box(_body, "admirals__seat");
        if (mine.Find(c => c.id == _cards.Admiral) is CardDef chosen) seat.Add(CardFace.Card(chosen, _cards, SeatZoom));
        var note = new Label(L.Text("admirals.home"));
        note.AddToClassList("admirals__note");
        _body.Add(note);

        var row = new ScrollView(ScrollViewMode.Horizontal);
        row.AddToClassList("admirals__home");
        Kit.Swipe(row);
        _body.Add(row);
        foreach (var card in mine.Where(c => c.id != _cards.Admiral))
        {
            var place = Box(row, "admirals__spare");
            place.Add(CardFace.Card(card, _cards, HomeZoom));
            place.RegisterCallback<ClickEvent>(_ => _cards.SetAdmiral(card.id));
        }
        if (row.childCount > 0) return;
        var none = new Label(L.Text("admirals.none"));
        none.AddToClassList("admirals__none");
        row.Add(none);
    }

    static VisualElement Box(VisualElement parent, string cls)
    {
        var box = new VisualElement();
        box.AddToClassList(cls);
        parent.Add(box);
        return box;
    }
}
