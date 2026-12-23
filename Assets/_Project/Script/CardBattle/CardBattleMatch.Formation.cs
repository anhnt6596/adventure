using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// A formation battle's drawing up: once the ship is in, the player puts troops on the fore deck, one to a place, for as
// much as the ship carries. Each card is one troop: put on the deck it is gone from the cards, taken back it is there again. A card is tapped and then a place, or dragged there; a troop already standing is moved the
// same two ways, changing places with whoever is there, and goes back to the cards when it is let go over them. How they
// stood when the fight began is kept, and stands ready the next time.
public partial class CardBattleMatch
{
    const int FormationColumns = 6, FormationRows = 3;

    // The camera comes in on the deck to draw up, and goes over to the bridge for the fight, near enough to have just both
    // sides in the picture from where they start.
    // The deck on the left, the first enemies on the right, both clear of the card bar and of a guide's line at the top.
    const float FormingDistance = 13f;
    const float FormingAhead = 1.7f;     // looks this far toward the enemy from the deck's middle,
    const float FormingBarRoom = 0.9f;   // and this far short of that, as the camera looks
    static readonly Vector2 FormingFacing = new Vector2(38f, -55f);   // pitch and yaw
    const float FightDistance = 23f;

    FormationGrid _deck;
    (CardDef card, Troop troop)[] _line = new (CardDef, Troop)[0];
    readonly List<SlotMark> _placeMarks = new List<SlotMark>();
    int _held = -1;        // the place whose troop is picked up; -1 for none
    int _pressed = -1;     // the place whose troop the finger came down on
    bool _dragged;         // ...and has since dragged off

    public bool Formation => Level != null && Level.mode == LevelMode.Formation;
    // The cards are the player's to use: while the fight is on, or while drawing up.
    public bool TakesCards => State == MatchState.Playing || State == MatchState.Forming;
    public int Capacity => _config.shipCapacity;
    public int Carried { get; private set; }
    public int Placed { get; private set; }
    public bool Moving => _held >= 0;
    // The card of the troop being dragged off its place: over the controls it is a card again.
    public CardDef DraggedOff => _dragged && _held >= 0 ? _line[_held].card : null;

    // Whether this card's troop is standing on the deck.
    public bool Standing(CardDef card)
    {
        foreach (var spot in _line) if (spot.card != null && spot.card == card) return true;
        return false;
    }

    public bool HasRoom(CardDef card) =>
        card != null && card.kind == CardKind.Troop && !Standing(card) && _deck != null && Placed < _deck.Count && Carried + card.load <= Capacity;

    // A place to point at: the free one nearest the middle of the front.
    public Vector3? OpenPlace
    {
        get
        {
            int best = -1;
            float nearest = float.MaxValue;
            for (int i = 0; i < _line.Length; i++)
            {
                if (_line[i].card != null) continue;
                var (row, column) = _deck.Of(i);
                float d = row * _deck.Columns + Mathf.Abs(column + 0.5f - _deck.Columns * 0.5f);
                if (d < nearest) (best, nearest) = (i, d);
            }
            return best >= 0 ? _deck.At(best) : (Vector3?)null;
        }
    }

    void BeginForming()
    {
        _deck = World.DeckFormation(FormationColumns, FormationRows);
        _line = new (CardDef, Troop)[_deck.Count];
        State = MatchState.Forming;
        _baseFallsIn = -1f;
        if (_camera != null && _pivot != null)
        {
            Vector3 toward = World.BridgeMiddle - _deck.Middle;
            toward.y = 0f;
            Vector3 at = _deck.Middle + toward.normalized * FormingAhead
                - Quaternion.Euler(0f, FormingFacing.y, 0f) * Vector3.forward * FormingBarRoom;
            EaseCamera(at, FormingDistance, FormingFacing);
        }
        if (Intro) return;   // it teaches the drawing up: the deck starts empty, however often it is played
        foreach (var (id, row, column) in Collection.Lineup)
        {
            var card = Hand.Get(Hand.SlotOf(id));
            int place = _deck.Index(row, column);
            if (place >= 0 && _line[place].card == null && HasRoom(card)) Place(card, place);
        }
    }

    // Both sides charge.
    public void Fight()
    {
        if (State != MatchState.Forming || Placed == 0) return;
        var lineup = new List<(string, int, int)>();
        for (int i = 0; i < _line.Length; i++)
            if (_line[i].card != null)
            {
                var (row, column) = _deck.Of(i);
                lineup.Add((_line[i].card.id, row, column));
            }
        Collection.SetLineup(lineup);
        LetGo();
        foreach (var mark in _placeMarks) mark.Hide();
        PoseTroop(null);
        Ghost(null);
        EaseCamera(World.BridgeMiddle, FightDistance);
        BeginPlay();
    }

    // Every enemy is down: the camera goes over to their base, which blows up once it is in the picture. Answers whether
    // it has.
    const float BaseFallsAfter = 1.2f;
    float _baseFallsIn;
    bool EnemyBaseFell(float dt)
    {
        if (World.EnemyBase == null) return true;
        if (_baseFallsIn < 0f)
        {
            Vector3 at = World.EnemyBasePosition;
            FollowWithCamera(() => at, FinaleDistance);
            _baseFallsIn = BaseFallsAfter;
        }
        else if ((_baseFallsIn -= dt) <= 0f) World.EnemyBase.Health.TakeDamage(1e9f, null);
        return World.EnemyBase == null;
    }

    void LetGo()
    {
        Selected = _held = _pressed = -1;
        _dragged = Dragging = false;
    }

    // A card tapped: picked, or put down again. With a troop picked up it is the way back to the cards for that one.
    void PickCard(int slot)
    {
        int held = _held, was = Selected;
        LetGo();
        if (slot < 0) return;
        if (held >= 0) TakeBack(held);
        else if (slot != was && HasRoom(Hand.Get(slot))) Selected = slot;
    }

    void Place(CardDef card, int place)
    {
        _line[place] = (card, World.CallTroop(card, _deck.At(place)));
        Carried += card.load;
        Placed++;
    }

    void TakeBack(int place)
    {
        var (card, troop) = _line[place];
        if (card == null) return;
        _line[place] = default;
        World.Dismiss(troop);
        Carried -= card.load;
        Placed--;
    }

    void Swap(int a, int b)
    {
        if (a == b) return;
        (_line[a], _line[b]) = (_line[b], _line[a]);
        foreach (int i in new[] { a, b })
            if (_line[i].troop != null) World.Station(_line[i].troop, _deck.At(i));
    }

    // The card dragged off the bar is let go.
    void DropCard()
    {
        var card = Hand.Get(Selected);
        int place = PlaceUnder(out _);
        LetGo();
        if (place >= 0 && _line[place].card == null && HasRoom(card)) Place(card, place);
    }

    void TapPlace(int place)
    {
        if (place < 0) LetGo();
        else if (Selected >= 0)
        {
            var card = Hand.Get(Selected);
            if (_line[place].card != null) { Selected = -1; _held = place; }
            else
            {
                Place(card, place);
                Selected = -1;
            }
        }
        else if (_held >= 0)
        {
            Swap(_held, place);
            _held = -1;
        }
        else if (_line[place].card != null) _held = place;
    }

    // The place under the finger; -1 for none, or when it is on the controls.
    int PlaceUnder(out bool overUi)
    {
        overUi = false;
        if (Pointer.current == null) return -1;
        Vector2 screen = Pointer.current.position.ReadValue();
        overUi = IsOverUi != null && IsOverUi(screen);
        return overUi ? -1 : Nearest(screen, _deck.Count, _deck.At, 0.35f, Mathf.Max(PickPixels, Screen.height * 0.05f));
    }

    void Form()
    {
        var pointer = Pointer.current;
        int place = PlaceUnder(out bool overUi);
        if (pointer != null && !Dragging)
        {
            Vector2 screen = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
            {
                _pressed = !overUi && Selected < 0 && place >= 0 && _line[place].card != null ? place : -1;
                _pressScreen = screen;
                _dragged = false;
            }
            else if (_pressed >= 0 && !_dragged && pointer.press.isPressed && (screen - _pressScreen).sqrMagnitude > PanThreshold * PanThreshold)
            {
                _dragged = true;
                _held = _pressed;
            }
            if (pointer.press.wasReleasedThisFrame)
            {
                if (_dragged)
                {
                    if (overUi) TakeBack(_held);
                    else if (place >= 0) Swap(_held, place);
                    _held = -1;
                }
                else if (!overUi && (_pressed >= 0 || _fieldPress && !Panning)) TapPlace(place);
                _pressed = -1;
                _dragged = false;
            }
        }
        ShowPlaces(place, overUi);
    }

    // The troop dragged off its place, left there see-through until it is put down.
    const float GhostFade = 0.4f;
    Troop _ghost;
    void Ghost(Troop troop)
    {
        if (_ghost == troop) return;
        if (_ghost != null) _ghost.Fade = 1f;
        _ghost = troop;
        if (troop != null) troop.Fade = GhostFade;
    }

    // While something is picked, every place it can go is marked; while it is dragged it is seen standing in the free one
    // under the finger, or else under the finger itself.
    void ShowPlaces(int aimed, bool overUi)
    {
        const float Share = 0.9f, Fill = 0.45f;
        bool picking = Selected >= 0, moving = _held >= 0;
        while (_placeMarks.Count < _deck.Count) _placeMarks.Add(SlotMark.Create(_root, _deck.Place * Share, 1f, _view.transform, Fill));
        for (int i = 0; i < _deck.Count; i++)
        {
            if (moving || picking && _line[i].card == null)
                _placeMarks[i].Show(_deck.At(i), open: true, aimed: i == aimed || i == _held, arrow: false);
            else _placeMarks[i].Hide();
        }
        var card = Dragging ? Hand.Get(Selected) : DraggedOff;
        bool home = _dragged && aimed == _held;   // back over its own place
        Ghost(_dragged && !home ? _line[_held].troop : null);
        Vector3 at = default;
        bool shown = card != null && !home && !overUi;
        if (shown && aimed >= 0 && _line[aimed].card == null) at = _deck.At(aimed);
        else if (shown) shown = Pointer.current != null && Ground(Pointer.current.position.ReadValue(), out at);
        PoseTroop(shown ? card : null, at);
    }
}
