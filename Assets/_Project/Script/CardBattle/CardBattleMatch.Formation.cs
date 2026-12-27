using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// A formation battle's drawing up: once the ship is in, the player puts troops on the fore deck, one to a place, for as
// much as the ship carries. A card put where one stands takes its place, and that one is a card again. Each card is one troop: put on the deck it is gone from the cards, taken back it is there again. A card is tapped and then a place, or dragged there; a troop already standing is moved the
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
    public int Capacity => Collection.ShipCapacity;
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

    // A duel: the round the level's boss comes down for. The player's admiral gets up for it too, if he is one who fights on
    // foot (his card has a figure for it). Both set out once the player has the armies charge (Duel), and are in the battle
    // only from the moment they are down on its first squares; while one is on his way his side has not lost.
    bool IsDuel(int round) => round > 0 && round < Rounds && Level.laterRounds[round - 1].duel;
    public bool DuelNext => IsDuel(Round + 1);
    CardDef Admiral => Hand.Get(Hand.SlotOf(Collection.Admiral));
    public CardDef Champion => Admiral is CardDef card && card.troop.playerFigure != TroopFigure.Capsule ? card : null;
    public bool ChampionComing { get; private set; }
    public bool BossComing { get; private set; }

    // The first square of the deck he comes to: in its back row, the middle one, or beside it when one of his own stands there.
    public Vector3 ChampionSpot
    {
        get
        {
            int back = _deck.Rows - 1, middle = _deck.Columns / 2;
            var squares = Enumerable.Range(0, _deck.Columns).OrderBy(c => Mathf.Abs(c - middle)).Select(c => _deck.At(back, c)).ToArray();
            int free = Array.FindIndex(squares, at => !World.Allies.Any(a =>
                Vector3.ProjectOnPlane(a.transform.position - at, Vector3.up).magnitude < BattleField.Side * 0.5f));
            return squares[Mathf.Max(0, free)];
        }
    }
    // The first square of his column the boss comes to from a spot on the ground.
    public Vector3 BossSpot(Vector3 from) => World.Field.Enemy.At(BossRow(from), Boss.column);
    int BossRow(Vector3 from) => World.Field.Enemy.FirstRow(from);
    FormationSpot Boss => EnemiesOf(Round).First(IsBoss);
    bool IsBoss(FormationSpot spot) => spot.id == Level.boss;
    FormationSpot[] EnemiesOf(int round) => round == 0 ? Level.formation : Level.laterRounds[round - 1].formation;

    void DrawUpEnemy()
    {
        var spots = EnemiesOf(Round);
        BossComing = IsDuel(Round) && spots.Any(IsBoss);
        World.DrawUpEnemy(BossComing ? spots.Where(s => !IsBoss(s)).ToArray() : spots);
    }

    public void BossLands(Vector3 at)
    {
        BossComing = false;
        var spot = Boss;
        spot.row = BossRow(at);
        var boss = World.DrawUpEnemy(new[] { spot });
        _boss = boss != null ? boss.Figure : null;
    }
    BlockFigure _boss;   // on his feet, and on his knees once he is beaten
    public bool HasDuel => Formation && Level.laterRounds.Any(r => r.duel);

    public void ChampionLands(Vector3 at)
    {
        ChampionComing = false;
        World.CallChampion(Champion, at);
    }

    // Whether there is anyone to fight with.
    public bool CanFight => State == MatchState.Forming && (Placed > 0 || ChampionComing);
    readonly HashSet<CardDef> _fell = new HashSet<CardDef>();
    // Those that fell in the round just fought.
    public IReadOnlyList<CardDef> Hurt => _hurt;
    readonly List<CardDef> _hurt = new List<CardDef>();

    // A card that can go on the deck, if only in another's place.
    public bool CanStand(CardDef card) => card != null && card.kind == CardKind.Troop && !Standing(card) && !Fallen(card) && _deck != null;
    public bool HasRoom(CardDef card) => CanStand(card) && Placed < _deck.Count && Carried + card.load <= Capacity;
    // Whether the ship still carries them all with this one on that place, whoever stands there gone.
    bool Fits(CardDef card, int place) => Carried - (_line[place].card?.load ?? 0) + card.load <= Capacity;

    // Told when a card is let go on a place the ship has no room for.
    public Action ShipFull { get; set; }

    // A place to point at: the free one nearest the middle of the front.
    public Vector3? OpenPlace => FirstOpen() is >= 0 and var place ? _deck.At(place) : (Vector3?)null;

    int FirstOpen() => FirstOpen(i => _line[i].card != null);
    int FirstOpen(Func<int, bool> taken)
    {
        int best = -1;
        float nearest = float.MaxValue;
        for (int i = 0; i < _line.Length; i++)
        {
            if (taken(i)) continue;
            var (row, column) = _deck.Of(i);
            float d = row * _deck.Columns + Mathf.Abs(column + 0.5f - _deck.Columns * 0.5f);
            if (d < nearest) (best, nearest) = (i, d);
        }
        return best;
    }

    void BeginForming()
    {
        OpenDeck();
        if (Intro) return;   // it teaches the drawing up: the deck starts empty, however often it is played
        foreach (var (id, row, column) in Collection.Lineup)
        {
            var card = Hand.Get(Hand.SlotOf(id));
            if (!HasRoom(card)) continue;
            int place = _deck.Index(row, column);   // off the deck when it was wider then: the best place left
            Place(card, place >= 0 && _line[place].card == null ? place : FirstOpen());
        }
    }

    void OpenDeck()
    {
        _deck = World.DeckFormation;
        _line = new (CardDef, Troop)[_deck.Count];
        Carried = Placed = 0;
        State = MatchState.Forming;
        _wonFor = 0f;
        ShowField();
    }

    // The round is won: the fallen are counted, everyone stops where they are, and the camera goes back to where they are drawn up. With
    // nobody left standing the battle is lost, though every enemy of the round fell too, unless the next is a duel: the admiral can still go.
    void Rest()
    {
        _hurt.Clear();
        var standing = new HashSet<Troop>(World.Allies.Select(a => a.Origin));
        foreach (var (card, troop) in _line)
            if (card != null && !standing.Contains(troop)) _hurt.Add(card);
        _fell.UnionWith(_hurt);
        if (World.AlliesStanding == 0 && !(DuelNext && Champion != null)) { Beaten(); return; }
        StandDown();
    }

    // Everyone stops where they are, and the camera goes back to where they are drawn up.
    void StandDown()
    {
        PutDown();
        World.Playing = false;
        State = MatchState.Resting;
        ShowField();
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
        DrawUpEnemy();
        Hand.MakeReady(Hand.SlotOf(Collection.Admiral));
        OpenDeck();
    }

#if UNITY_EDITOR
    // The enemy of this round drawn up again, of that color, before the fight.
    public void DebugEnemyColor(int color)
    {
        if (State != MatchState.Forming) return;
        World.EnemyColor = color;
        foreach (var troop in World.Enemies.ToArray()) World.Dismiss(troop);
        DrawUpEnemy();
    }
#endif

    // On to the next round, once what there was to see between the two is over (RoundBreak): its enemies stand ready,
    // and those of the player's still standing are back in their places, as good as new. The admiral's
    // skill is one for the whole battle: used, it does not come back.
    public void NextRound()
    {
        if (State != MatchState.Resting) return;
        foreach (var troop in World.Allies.ToArray()) World.Dismiss(troop);
        Round++;
        DrawUpEnemy();
        ChampionComing = IsDuel(Round) && Champion != null;
        if (ChampionComing) Hand.Spend(Hand.SlotOf(Champion.id));   // on his feet he has no button for his skill
        var stood = _line;
        OpenDeck();
        for (int i = 0; i < stood.Length; i++)
            if (HasRoom(stood[i].card)) Place(stood[i].card, i);
    }

    // Both sides charge.
    public void Fight()
    {
        if (!CanFight) return;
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

    // Every enemy of the round is down, and a moment on the winners is over: in real seconds, whatever the battle's speed.
    const float WinnersFor = 0.6f;
    float _wonFor;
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
        else if (slot != was && CanStand(Hand.Get(slot))) Selected = slot;
    }

    void Place(CardDef card, int place)
    {
        _line[place] = (card, World.CallTroop(card, _deck.At(place)));
        Carried += card.load;
        Placed++;
    }

    // A card from the bar put on a place; whoever stood there goes back to the bar.
    void PutCard(CardDef card, int place)
    {
        if (!CanStand(card)) return;
        if (!Fits(card, place)) { ShipFull?.Invoke(); return; }
        TakeBack(place);
        Place(card, place);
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
        if (place >= 0) PutCard(card, place);
    }

    void TapPlace(int place)
    {
        if (place < 0) LetGo();
        else if (Selected >= 0)
        {
            PutCard(Hand.Get(Selected), place);
            Selected = -1;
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

    // While something is picked, every place it can go is marked; while it is dragged it is seen standing in the one under
    // the finger, whose own troop turns see-through for a card, or else under the finger itself.
    void ShowPlaces(int aimed, bool overUi)
    {
        const float Share = 0.9f, Fill = 0.45f;
        bool picking = Selected >= 0, moving = _held >= 0;
        while (_placeMarks.Count < _deck.Count) _placeMarks.Add(SlotMark.Create(_root, _deck.Place * Share, 1f, _view.transform, Fill));
        for (int i = 0; i < _deck.Count; i++)
        {
            if (moving || picking && Fits(Hand.Get(Selected), i))
                _placeMarks[i].Show(_deck.At(i), open: true, aimed: i == aimed || i == _held, arrow: false);
            else _placeMarks[i].Hide();
        }
        var card = Dragging ? Hand.Get(Selected) : _dragged && _held >= 0 ? _line[_held].card : null;
        bool home = _dragged && aimed == _held;   // back over its own place
        bool lands = card != null && aimed >= 0 && (Dragging ? Fits(card, aimed) : _line[aimed].card == null);
        Ghost(Dragging && lands ? _line[aimed].troop : _dragged && !home ? _line[_held].troop : null);
        Vector3 at = default;
        bool shown = card != null && !home && !overUi;
        if (shown && lands) at = _deck.At(aimed);
        else if (shown) shown = Pointer.current != null && Ground(Pointer.current.position.ReadValue(), out at);
        PoseTroop(shown ? card : null, at);
    }
}
