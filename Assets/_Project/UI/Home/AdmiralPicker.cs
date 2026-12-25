using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;
using Seat = CardCollection.Seat;

// The admirals taken into battle, one to three: the seats on the ship, and under them those staying home. A tap on one at home
// seats it, asking for the seat to take when all are full; a tap on one seated sends it home. Kept at once, no confirming.
public sealed class AdmiralPicker : VisualElement
{
    const float SeatZoom = 1f, HomeZoom = .72f;
    static readonly Seat[] Seats = { Seat.Left, Seat.Commander, Seat.Right };

    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly VisualElement _body = new VisualElement();
    string _waiting;      // the one at home waiting for a seat to take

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

    string At(Seat seat) => _cards.Officer(_cards.ActiveDeck, seat);
    CardDef Def(string id) => id == null ? null : _config.deck.FirstOrDefault(c => c != null && c.id == id);

    void Build()
    {
        _body.Clear();
        var seats = Box(_body, "admirals__seats");
        foreach (var seat in Seats)
        {
            var place = Box(seats, "admirals__seat");
            place.EnableInClassList("admirals__seat--asked", _waiting != null);
            if (Def(At(seat)) is CardDef card) place.Add(CardFace.Card(card, _cards, SeatZoom));
            else Box(place, "icon--plus").AddToClassList("admirals__plus");
            place.RegisterCallback<ClickEvent>(_ => TapSeat(seat));
        }
        var note = new Label(_waiting == null ? L.Text("admirals.home") : L.Text("admirals.swap", CardFace.NameOf(Def(_waiting))));
        note.AddToClassList("admirals__note");
        _body.Add(note);

        var row = new ScrollView(ScrollViewMode.Horizontal);
        row.AddToClassList("admirals__home");
        Kit.Swipe(row);
        _body.Add(row);
        foreach (var card in _config.deck.Where(c => c != null && c.kind == CardKind.Admiral && _cards.Owns(c.id)
                     && Seats.All(s => At(s) != c.id)))
        {
            var place = Box(row, "admirals__spare");
            place.EnableInClassList("admirals__spare--waiting", _waiting == card.id);
            place.Add(CardFace.Card(card, _cards, HomeZoom));
            place.RegisterCallback<ClickEvent>(_ => TapHome(card.id));
        }
        if (row.childCount > 0) return;
        var none = new Label(L.Text("admirals.none"));
        none.AddToClassList("admirals__none");
        row.Add(none);
    }

    void TapHome(string id)
    {
        var free = Seats.Where(s => At(s) == null).ToArray();
        if (free.Length > 0)
        {
            _waiting = null;
            _cards.AssignOfficer(free[0], id);
            return;
        }
        _waiting = _waiting == id ? null : id;
        Build();
    }

    void TapSeat(Seat seat)
    {
        if (_waiting != null)
        {
            string id = _waiting;
            _waiting = null;
            _cards.AssignOfficer(seat, id);
        }
        else if (At(seat) == null) return;
        else if (Seats.Count(s => At(s) != null) > 1) _cards.AssignOfficer(seat, null);
        else Toast.Show(this, L.Text("admirals.last"));
    }

    static VisualElement Box(VisualElement parent, string cls)
    {
        var box = new VisualElement();
        box.AddToClassList(cls);
        parent.Add(box);
        return box;
    }
}
