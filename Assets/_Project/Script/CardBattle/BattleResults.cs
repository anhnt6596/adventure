using System.Linq;
using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

public partial class CardBattleHUD
{
    // Restart recreates the scene and match. Consume the request once, after injection.
    static int? _replayLevel;
    bool _leaving;
    VisualElement _refill;

    static VisualElement Part(VisualElement parent, string cls)
    {
        var part = new VisualElement { pickingMode = PickingMode.Ignore };
        part.AddToClassList(cls);
        parent.Add(part);
        return part;
    }

    static Label Caption(VisualElement parent, string text, string cls)
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(cls);
        parent.Add(label);
        return label;
    }

    const int Farewells = 5;   // lines each admiral has for a lost battle
    bool _farewellSaid;

    // The admiral calls his side back: his lines in turn from one loss to the next, and one of its own when a single
    // enemy was left standing.
    async UniTaskVoid SayFarewell(CancellationToken ct)
    {
        var cards = _match.Collection;
        string admiral = cards.Admiral, key = Speaker.AdmiralKey("retreat", admiral);
        long lost = cards.Lifetime(GoalStat.Battles) - cards.Lifetime(GoalStat.Wins);
        bool close = _match.Formation && _match.World.EnemiesStanding == 1;
        _match.DialogueActive = true;
        try { await DialogueService.Play(_screen, ct, (Speaker.Admiral(admiral), key + (close ? ".close" : "." + (1 + Mathf.Max(0, (int)(lost % Farewells)))))); }
        finally
        {
            _match.DialogueActive = false;
            _farewellSaid = true;
        }
    }

    void ShowResults()
    {
        Time.timeScale = 1;
        _fast = false;
        _match.Paused = false;
        bool won = _match.State == MatchState.Won, retreat = _match.Retreats;
        var cards = _match.Collection;
        _root.Clear();
        _root.pickingMode = PickingMode.Position;
        _root.AddToClassList(won ? "victory" : "defeat");
        _root.EnableInClassList("retreat", retreat);   // over the ship and her admiral, still there
        if (!retreat)
        {
            Part(_root, "result-light").style.backgroundImage = Kit.Glow;
            Part(_root, "result-heart").style.backgroundImage = Kit.Glow;
            Part(_root, "result-floor").style.backgroundImage = Kit.Rise;
        }
        if (won) _root.Add(Reveal.Rays());
        if (!retreat) _root.Add(Reveal.Weather(!won));
        _safe.Clear();
        _root.Add(_safe);
        _endScreen = Part(_safe, "result");
        _endScreen.StretchToParentSize();
        if (!retreat)
        {
            var ribbon = Reveal.Ribbon(L.Text(won ? "hud.victory" : "hud.defeat"));
            _endScreen.Add(ribbon);
            Reveal.Land(ribbon, 0f, .42f);
        }
        if (won && !_match.Intro)
        {
            var stars = Part(_endScreen, "result-stars");
            for (int i = 0; i < 3; i++)
            {
                var star = Part(stars, "result-star");
                star.EnableInClassList("middle", i == 1);
                star.style.rotate = new Rotate(Angle.Degrees((i - 1) * 12));
                if (i < _match.StarsWon) Reveal.Land(Part(star, "result-star__earned"), .45f + .12f * i);
            }
        }
        else if (!won && !retreat)
        {
            var boat = Part(_endScreen, "adrift");
            boat.schedule.Execute(() => boat.style.translate = new Translate(0, 9 * Mathf.Sin(Time.unscaledTime * 2))).Every(32);
        }

        string title = _match.Intro ? L.Text("hud.intro")
            : L.Text(_match.FirstClear ? "hud.first" : "hud.stage", _match.LevelIndex + 1);
        if (!retreat) Caption(_endScreen, title, "result-stage");
        if (!_match.Intro)
        {
            ShowPrizes();
            if (!won)
            {
                ShowTip();
                void UpdateTip()
                {
                    _endScreen.Q(className: "result-tip")?.RemoveFromHierarchy();
                    ShowTip();
                }
                cards.Changed += UpdateTip;
                _endScreen.RegisterCallback<DetachFromPanelEvent>(_ => cards.Changed -= UpdateTip);
            }
            else if (_match.UnlockedNext && _match.LevelIndex + 1 < _config.levels.Length)
            {
                var unlocked = Part(_endScreen, "result-unlock");
                Part(unlocked, "chart");
                Caption(unlocked, L.Text("hud.unlock", _match.LevelIndex + 2), "body-text");
            }
        }

        var actions = Part(_endScreen, "result-actions");
        actions.Add(Kit.Button(L.Text("hud.home"), Kit.Role.Blue, Kit.Size.Large, () => Leave(Destination.Home)));
        if (_match.Intro) return;
        var replay = Kit.Button(L.Text("hud.replay"), Kit.Role.Green, Kit.Size.Large, () => Leave(Destination.Replay));
        actions.Add(replay);
        Kit.Price(replay, L.Text("hud.replay"), "icon--energy", cards.EnergyCost(_match.LevelIndex), false);
        var price = replay.Q<Label>(className: "btn__amount");
        var held = PageHeader.Pill(Part(_endScreen, "result-energy"), "icon--energy", Refill);
        void Refresh()
        {
            held.text = $"{cards.Energy}/{cards.EnergyMax}";
            bool shortOf = !cards.CanAffordLevel(_match.LevelIndex);
            price.EnableInClassList("btn__amount--short", shortOf);
            held.EnableInClassList("pill__value--short", shortOf);
        }
        Refresh();
        held.schedule.Execute(Refresh).Every(500);
    }

    enum Destination { Home, Replay, Shop, Deck }

    // card: the one shown when the player went to the shop.
    void Leave(Destination destination, CardDef card = null)
    {
        if (_leaving || _refill != null) return;
        if (destination == Destination.Replay && !_match.Intro && !_match.Collection.CanAffordLevel(_match.LevelIndex))
        {
            Refill();
            return;
        }
        _leaving = true;
        if (destination == Destination.Replay) _replayLevel = _match.LevelIndex;
        if (destination == Destination.Shop) HomeView.RequestShopOnReturn(card?.id);
        if (destination == Destination.Deck) HomeView.RequestDeckOnReturn();
        _match.Restart();
    }

    // What the battle gave, and only that: a player level it reached is shown, with its gifts, by the lobby's level-up
    // popup.
    void ShowPrizes()
    {
        var scroll = new ScrollView(ScrollViewMode.Horizontal);
        scroll.AddToClassList("prize-scroll");
        Kit.Swipe(scroll);
        scroll.contentContainer.AddToClassList("prize-row");
        scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(e =>
        {
            scroll.contentContainer.style.justifyContent = e.newRect.width > scroll.contentViewport.layout.width + 1
                ? Justify.FlexStart : Justify.Center;
        });
        _endScreen.Add(scroll);
        float delay = .62f;
        void Give(RewardSlot slot)
        {
            scroll.Add(slot.Explained(_root));
            Reveal.Land(slot, delay, .4f);
            delay += .08f;
        }
        if (_match.DogCoinsWon > 0) Give(RewardSlot.Coins(_match.DogCoinsWon));
        if (_match.GemsWon > 0) Give(RewardSlot.Gems(_match.GemsWon));
        if (_match.XpWon > 0) Give(RewardSlot.Xp(_match.XpWon));
        if (_match.GrantedChest != null)
            Give(RewardSlot.Of(new Prize { kind = PrizeKind.Chest, chest = _match.GrantedChest.id, amount = 1 }, _config));
        var gift = _config.deck.FirstOrDefault(c => c != null && c.id == _match.GrantedCard);
        if (gift != null) Give(RewardSlot.Of(gift));
        foreach (var (prize, card) in _match.FirstWinPrizes) Give(RewardSlot.Of(prize, _config, card, _match.Collection));
        foreach (var group in _match.ItemsWon.GroupBy(id => id))
            if (_match.Collection.Item(group.Key) is ItemDef item) Give(RewardSlot.Of(item, group.Count()));
    }

    // After a defeat: the one thing worth doing now, why, and a button that leads to it, an arrow over the button. With
    // nothing to do, a word on how to fight instead.
    void ShowTip()
    {
        var cards = _match.Collection;
        var deck = cards.Deck.Append(cards.Admiral)
            .Select(id => _config.deck.FirstOrDefault(c => c != null && c.id == id)).Where(c => c != null).ToList();
        var panel = Part(_endScreen, "result-tip");
        var tip = PowerTip.Best(cards, _config);
        if (tip == null)
        {
            string hint = deck.Any(c => c.kind == CardKind.Artillery || c.kind == CardKind.Admiral && c.skill == CardKind.Artillery)
                ? "hud.aim" : deck.Count(c => c.kind == CardKind.Troop) >= 2 ? "hud.group" : "hud.upgrade";
            Caption(panel, L.Text(hint), "body-text");
            return;
        }

        var (why, action) = tip.Kind switch
        {
            TipKind.Unlock => ("hud.tip.unlock", "cards.unlock"),
            TipKind.Equip => ("hud.tip.equip", "cards.equip"),
            TipKind.Promote => ("hud.tip.promote", "cards.promote"),
            TipKind.RankUp => ("hud.tip.rank", "cards.rankUp"),
            TipKind.Craft => ("hud.tip.craft", "hud.craft"),
            TipKind.LevelUp => ("hud.tip.level", "cards.levelUp"),
            TipKind.Deck => ("hud.tip.deck", "cards.editDeck"),
            _ => ("hud.tip.chest", "shop.open")
        };
        if (tip.Card != null) Part(panel, "tip-picture").style.backgroundImage = CardPortrait.For(tip.Card);
        else Part(panel, "tip-chest").AddToClassList("icon--menu-chest");
        var words = Part(panel, "tip-words");
        if (tip.Card != null) Caption(words, CardFace.NameOf(tip.Card), "tip-name");
        Caption(words, L.Text(why), "tip-why");
        var go = Kit.Button(L.Text(action), Kit.Role.Blue, Kit.Size.Large, () =>
        {
            if (tip.Kind == TipKind.Chest) Leave(Destination.Shop);
            else if (tip.Kind == TipKind.Deck) Leave(Destination.Deck);
            else _ui.Show<CardPopup>()?.Bind(tip.Card, cards, _config, card => Leave(Destination.Shop, card),
                deck.Contains(tip.Card) ? deck : new System.Collections.Generic.List<CardDef> { tip.Card }, tip.Kind);
        });
        panel.Add(go);
        panel.Add(new GuideArrow(() => go));
    }

    void Refill()
    {
        if (_refill != null) return;
        _refill = new EnergyPopup(_match.Collection);
        _refill.RegisterCallback<DetachFromPanelEvent>(_ => _refill = null);
        _ui.ShowIn(_root, _refill);
    }
}
