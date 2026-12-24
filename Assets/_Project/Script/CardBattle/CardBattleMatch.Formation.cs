using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// A formation battle's drawing up: once the ship is in, the player puts troops on the fore deck, one to a place, for as
// much as the ship carries. Each card is one troop: put on the deck it is gone from the cards, taken back it is there again. A card is tapped and then a place, or dragged there; a troop already standing is moved the
// same two ways, changing places with whoever is there, and goes back to the cards when it is let go over them. How they
// stood when the fight began is kept, and stands ready the next time.
public partial class CardBattleMatch
{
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

    // A battle may take several rounds, each against its own enemies. A dog that falls is out for the rest of the
    // battle; those still standing recover and are drawn up again, and the admiral has his skill back.
    public int Round { get; private set; }   // from 0
    public int Rounds => Formation ? 1 + Level.laterRounds.Length : 1;
    public bool Fallen(CardDef card) => _fell.Contains(card);
    readonly HashSet<CardDef> _fell = new HashSet<CardDef>();
    // Those that fell in the round just fought.
    public IReadOnlyList<CardDef> Hurt => _hurt;
    readonly List<CardDef> _hurt = new List<CardDef>();

    public bool HasRoom(CardDef card) =>
        card != null && card.kind == CardKind.Troop && !Standing(card) && !Fallen(card) && _deck != null && Placed < _deck.Count && Carried + card.load <= Capacity;

    // A place to point at: the free one nearest the middle of the front.
    public Vector3? OpenPlace => FirstOpen() is >= 0 and var place ? _deck.At(place) : (Vector3?)null;

    int FirstOpen()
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
        return best;
    }

    // Drawing up is seen from close by the deck, or from where both sides are in the picture; it is done just the same.
    bool _overview;
    public void SwitchView()
    {
        if (State != MatchState.Forming) return;
        _overview = !_overview;
        EaseCamera(_overview ? BattleView.Overview : BattleView.Forming);
    }

    void BeginForming()
    {
        OpenDeck(overview: false);
        if (Intro) return;   // it teaches the drawing up: the deck starts empty, however often it is played
        foreach (var (id, row, column) in Collection.Lineup)
        {
            var card = Hand.Get(Hand.SlotOf(id));
            if (!HasRoom(card)) continue;
            int place = _deck.Index(row, column);   // off the deck when it was wider then: the best place left
            Place(card, place >= 0 && _line[place].card == null ? place : FirstOpen());
        }
    }

    void OpenDeck(bool overview)
    {
        _overview = overview;
        _deck = World.DeckFormation;
        _line = new (CardDef, Troop)[_deck.Count];
        Carried = Placed = 0;
        State = MatchState.Forming;
        _wonFor = 0f;
        EaseCamera(overview ? BattleView.Overview : BattleView.Forming);
    }

    // The round is won: the fallen are counted, everyone stops where they are, and the camera goes back to the deck. With
    // nobody left to go on with, the battle is lost.
    void Rest()
    {
        _hurt.Clear();
        var standing = new HashSet<Troop>(World.Allies.Select(a => a.Origin));
        foreach (var (card, troop) in _line)
            if (card != null && !standing.Contains(troop)) _hurt.Add(card);
        _fell.UnionWith(_hurt);
        bool anyLeft = Hand.BarSlots.Select(Hand.Get).Any(c => c.kind == CardKind.Troop && !Fallen(c) && c.load <= Capacity);
        if (!anyLeft) { End(MatchState.Lost); return; }
        StandDown();
    }

    // Everyone stops where they are, and the camera goes back to the deck.
    void StandDown()
    {
        PutDown();
        World.Playing = false;
        State = MatchState.Resting;
        EaseCamera(BattleView.Forming);
    }

    // Nobody is left standing: the battle is lost. The game's first is only fought over again (StartOver, called by its script).
    void Beaten()
    {
        if (Intro) StandDown();
        else End(MatchState.Lost);
    }

    // The same battle from its drawing up: the deck empty, every enemy back in its place, the admiral's skill ready.
    public void StartOver()
    {
        if (State != MatchState.Resting) return;
        foreach (var troop in World.Allies.Concat(World.Enemies).ToArray()) World.Dismiss(troop);
        World.DrawUpEnemy(Level.formation);
        Hand.MakeReady(Hand.SlotOf(Collection.Admiral));
        OpenDeck(overview: false);
    }

    // On to the next round, once what there was to see between the two is over (RoundBreak): its enemies stand ready,
    // and those of the player's still standing are back in their places, as good as new. Seen from above, for the
    // enemies are new.
    public void NextRound()
    {
        if (State != MatchState.Resting) return;
        foreach (var troop in World.Allies.ToArray()) World.Dismiss(troop);
        Round++;
        World.DrawUpEnemy(Level.laterRounds[Round - 1].formation);
        Hand.MakeReady(Hand.SlotOf(Collection.Admiral));
        var stood = _line;
        OpenDeck(overview: true);
        for (int i = 0; i < stood.Length; i++)
            if (HasRoom(stood[i].card)) Place(stood[i].card, i);
    }

    // Both sides charge.
    public void Fight()
    {
        if (State != MatchState.Forming || Placed == 0) return;
        if (Round == 0) KeepLineup();
        LetGo();
        foreach (var mark in _placeMarks) mark.Hide();
        PoseTroop(null);
        Ghost(null);
        EaseCamera(BattleView.Fight);
        BeginPlay();
    }

    // How they stand, for the next battle.
    void KeepLineup()
    {
        var lineup = new List<(string, int, int)>();
        for (int i = 0; i < _line.Length; i++)
            if (_line[i].card != null)
            {
                var (row, column) = _deck.Of(i);
                lineup.Add((_line[i].card.id, row, column));
            }
        Collection.SetLineup(lineup);
    }

    // Every enemy is down: a moment on the winners, then the camera goes slowly over to the enemy's base, which blows up
    // once it is in the picture. Answers whether it has. In real seconds, as the camera moves, whatever the battle's speed.
    const float WinnersFor = 0.6f, TurnToBase = 0.8f, BaseFallsAfter = 2.8f;
    float _wonFor;
    bool EnemyBaseFell()
    {
        if (World.EnemyBase == null) return true;
        float before = _wonFor;
        if (Time.timeScale > 0f) _wonFor += Time.unscaledDeltaTime;
        if (before < WinnersFor && _wonFor >= WinnersFor)
            HoldCamera(BattleView.BaseFalls, LookOf(BattleView.BaseFalls), TurnToBase);
        if (_wonFor >= BaseFallsAfter) World.EnemyBase.Health.TakeDamage(1e9f, null);
        return World.EnemyBase == null;
    }

    // Every enemy of the round is down: the same moment on the winners.
    bool RoundSettled()
    {
        if (Time.timeScale > 0f) _wonFor += Time.unscaledDeltaTime;
        return _wonFor >= WinnersFor;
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

    // The troop of a card that has changed since it was put on the deck is called up anew, on the same place.
    void Restand(CardDef card)
    {
        for (int i = 0; i < _line.Length; i++)
        {
            if (_line[i].card != card) continue;
            TakeBack(i);
            Place(card, i);
        }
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
                else if (!overUi && (_pressed >= 0 || _camera.Pressed && !Panning)) TapPlace(place);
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
