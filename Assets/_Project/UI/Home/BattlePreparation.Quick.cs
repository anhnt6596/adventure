using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

sealed partial class BattlePreparation
{
    // Width and pitch match the 960px prototype at 2x. One green frame travels with the scroll content.
    const float Pitch = 195, Separation = 26;
    readonly Dictionary<string, VisualElement> _tiles = new();
    VisualElement _party, _pips, _browse;
    Label _notice;
    int _shownDeck = -1;
    bool _changingAction, _dragged;
    IVisualElementScheduledItem _slide, _noticeTimer;

    IEnumerable<CardDef> OwnedActions()
    {
        return _cards.CardOrder(_config.deck.Where(c => _cards.CanEquipCard(c) && _cards.Owns(c.id)));
    }

    void QuickHand(VisualElement footer)
    {
        _tiles.Clear();
        _pips = Box(footer, "pr-pips", () => _slots.scrollOffset = Vector2.zero);
        for (int i = 0; i < _cards.DeckSize; i++) Box(_pips, "pr-pip");
        _notice = Text(footer, "pr-notice", "");
        _notice.AddToClassList("body-text");
        _slots = Scroll(footer, "pr-actions", true);
        var track = Box(_slots, "pr-track");
        _party = Box(track, "pr-party");
        _party.pickingMode = PickingMode.Ignore;
        foreach (var card in OwnedActions())
        {
            string id = card.id;
            var tile = Box(track, "pr-action", () => ToggleAction(id));
            tile.Add(CardFace.Card(card, _cards, .78f));
            _tiles.Add(id, tile);
        }
        _browse = Box(footer, "pr-browse", () =>
        {
            float x = _slots.scrollOffset.x;
            float limit = _slots.horizontalScroller.highValue;
            _slots.scrollOffset = new Vector2(x >= limit - 1 ? 0 : Mathf.Min(limit, x + 7 * Pitch), 0);
        });
        Box(_browse, "icon--arrow-right").AddToClassList("pr-browse-icon");
        void Arrow()
        {
            float limit = _slots.horizontalScroller.highValue;
            _browse.style.display = limit > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            _browse.style.rotate = new Rotate(Angle.Degrees(_slots.scrollOffset.x >= limit - 1 ? 180 : 0));
        }
        _slots.horizontalScroller.valueChanged += _ => Arrow();
        _slots.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => Arrow());
        track.RegisterCallback<GeometryChangedEvent>(_ => Arrow());
        _slots.schedule.Execute(Arrow);
        EnableSwipe(_slots);
        ArrangeActions(track, false);
    }

    void ToggleAction(string id)
    {
        if (_dragged) return;
        _noticeTimer?.Pause();
        _notice.text = "";
        if (!_cards.InDeck(id) && _cards.Deck.Count >= _cards.DeckSize)
        {
            _slots.scrollOffset = Vector2.zero;
            _notice.text = L.Text("prep.full");
            _noticeTimer = _notice.schedule.Execute(() => _notice.text = "").StartingIn(2200);
            return;
        }
        // ToggleDeck saves synchronously. Keep the existing scroll view and camera alive for the move.
        _changingAction = true;
        try { _cards.ToggleDeck(id); }
        finally { _changingAction = false; }
        ArrangeActions(_party.parent, true);
        if (_cards.Deck.Count == _cards.DeckSize) _slots.scrollOffset = Vector2.zero;
    }

    void ArrangeActions(VisualElement track, bool animate)
    {
        _slide?.Pause();
        var order = OwnedActions().OrderByDescending(c => _cards.InDeck(c.id)).ToArray();
        int count = order.Count(c => _cards.InDeck(c.id));
        PlayButton.SetEnabled(count > 0);
        for (int i = 0; i < _pips.childCount; i++) _pips[i].EnableInClassList("pr-on", i < count);
        float split = count > 0 && count < order.Length ? Separation : 0;
        track.style.width = order.Length * Pitch + split + 82;
        var moves = new List<(VisualElement tile, float from, float to)>();
        for (int i = 0; i < order.Length; i++)
        {
            var tile = _tiles[order[i].id];
            float x = 20 + i * Pitch + (i >= count ? split : 0);
            moves.Add((tile, tile.style.left.value.value, x));
        }
        float start = Time.unscaledTime;
        float from = _party.style.width.value.value, to = count * Pitch + 16;
        _party.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        void Step()
        {
            float t = animate ? Mathf.Clamp01((Time.unscaledTime - start) / .24f) : 1;
            float progress = 1 - Mathf.Pow(1 - t, 3);
            _party.style.width = Mathf.Lerp(from, to, progress);
            foreach (var move in moves)
                move.tile.style.left = Mathf.Lerp(move.from, move.to, progress);
            if (t >= 1) _slide?.Pause();
        }
        if (animate) _slide = track.schedule.Execute(Step).Every(16);
        Step();
    }

    // ScrollView handles touch inertia. Support mouse dragging in the desktop build as well.
    void EnableSwipe(ScrollView view)
    {
        float down = 0, offset = 0;
        int mouse = -1;
        view.RegisterCallback<PointerDownEvent>(e =>
        {
            _dragged = false;
            if (e.pointerType != UnityEngine.UIElements.PointerType.mouse || e.button != 0) return;
            mouse = e.pointerId;
            down = view.WorldToLocal(e.position).x;
            offset = view.scrollOffset.x;
        }, TrickleDown.TrickleDown);
        view.RegisterCallback<PointerMoveEvent>(e =>
        {
            if (mouse != e.pointerId || (e.pressedButtons & 1) == 0) return;
            float delta = down - view.WorldToLocal(e.position).x;
            if (!_dragged && Mathf.Abs(delta) < 10) return;
            _dragged = true;
            view.CapturePointer(mouse);
            view.scrollOffset = new Vector2(Mathf.Clamp(offset + delta, 0, view.horizontalScroller.highValue), 0);
        });
        void End(int id)
        {
            if (id != mouse) return;
            if (_dragged && view.HasPointerCapture(id)) view.ReleasePointer(id);
            mouse = -1;
        }
        view.RegisterCallback<PointerUpEvent>(e => End(e.pointerId));
        view.RegisterCallback<PointerCancelEvent>(e => End(e.pointerId));
    }
}
