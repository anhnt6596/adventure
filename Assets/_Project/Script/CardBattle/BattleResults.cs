using System.Linq;
using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

public partial class CardBattleHUD
{
    // Restart recreates the scene and match. Consume the request once, after injection.
    static int? _replayLevel, _replayHunt;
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
    bool _lastWordSaid;

    // Before the results: what the level has to say once won, or, lost, the admiral. After the game's first battle he calls
    // everyone home, and there are no results. He calls his side
    // back: his lines in turn from one loss to the next, and one of its own when a single
    // enemy was left standing.
    async UniTaskVoid SayLastWord(CancellationToken ct)
    {
        var talk = StoryTalk.AfterWin(_match);
        var cards = _match.Collection;
        string admiral = cards.Admiral, key = Speaker.AdmiralKey("retreat", admiral);
        long lost = cards.Lifetime(GoalStat.Battles) - cards.Lifetime(GoalStat.Wins);
        bool close = _match.Formation && _match.World.EnemiesStanding == 1;
        _match.DialogueActive = true;
        try
        {
            if (_match.Intro) await DialogueService.Play(_screen, ct, (Speaker.Admiral(admiral), Speaker.AdmiralKey("intro.home", admiral)));
            else if (talk != null) await StoryTalk.Say(_screen, _match, talk, ct);
            else await DialogueService.Play(_screen, ct, (Speaker.Admiral(admiral), key + (close ? ".close" : "." + (1 + Mathf.Max(0, (int)(lost % Farewells))))));
        }
        finally
        {
            _match.DialogueActive = false;
            _lastWordSaid = true;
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
        if (retreat) _match.RaiseAdmiral();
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
        var hunt = _match.Hunt;
        if (won && hunt == null)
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
            boat.schedule.Execute(() => boat.style.translate = new Translate(0, 9 * Mathf.Sin(Time.unscaledTime * 2))).Every(Kit.EachFrame);
        }

        string title = hunt != null
            ? L.Text("hunt.result", L.Text("chapter." + _config.chapters[hunt.Chapter(_config)].id), _match.HuntCleared, _match.Rounds)
            : L.Text(_match.FirstClear ? "hud.first" : "hud.stage", _config.LevelCode(_match.LevelIndex));
        if (!retreat) Caption(_endScreen, title, "result-stage");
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
        else if (_match.Opened.Count > 0)
        {
            var unlocked = Part(_endScreen, "result-unlock");
            var open = Kit.Button("", Kit.Role.Blue, Kit.Size.Large, () => Leave(Destination.Map));
            open.AddToClassList("result-unlock__open");
            Part(open, "chart");
            Caption(open, L.Text("hud.unlock", string.Join(", ", _match.Opened.Select(_config.LevelCode))), "body-text");
            unlocked.Add(open);
            if (_match.Opened.Count == 1 && NextLevelTutorial.Due(cards)) Lead(open, "guide.next.level", destroyCancellationToken).Forget();
        }

        var actions = Part(_endScreen, "result-actions");
        // Back to the island; to unlock the first card, or to put its first items on one, the newcomer is led on there.
        string hint = !won ? null : UnlockCardTutorial.Due(cards, _config) != null ? "guide.unlock.leave"
            : OutfitCardTutorial.Due(cards, _config) != null ? "guide.outfit.leave" : null;
        var back = Kit.Button(L.Text("hud.back"), Kit.Role.Blue, Kit.Size.HalfAction, () => Leave(Destination.Home));
        actions.Add(back);
        if (hint != null) Lead(back, hint, destroyCancellationToken).Forget();
        // A hunt's run again takes another of today's.
        if (hunt != null)
        {
            actions.Add(new HuntButton(cards, _config, hunt, L.Text("hud.replay"), true, Kit.Size.HalfAction, () => Leave(Destination.Replay)));
            return;
        }
        var replay = Kit.Button(L.Text("hud.replay"), Kit.Role.Green, Kit.Size.HalfAction, () => Leave(Destination.Replay));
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

    // There is something to learn next: the button that leads there is the one thing to tap, once the rewards have landed and any level-up is closed.
    async UniTaskVoid Lead(Button button, string hint, CancellationToken ct)
    {
        var cards = _match.Collection;
        await UniTask.Delay(System.TimeSpan.FromSeconds(_prizesLanded), ignoreTimeScale: true, cancellationToken: ct);
        await UniTask.WaitUntil(() => cards.PlayerLevel <= cards.LevelShown && _refill == null, cancellationToken: ct);
        using var stage = new GuideStage(_match, _root, still: false);
        stage.Text = L.Text(hint);
        while (!_leaving && button.panel != null)
        {
            Rect lit = stage.Light(button);
            stage.PointAt(new Vector2(lit.center.x, lit.y - 8f - GuideArrow.Bob));
            await UniTask.Yield(PlayerLoopTiming.Update, ct);
        }
    }

    enum Destination { Home, Replay, Map }

    // On the map the level just opened comes up, ready to fight; where the way forks the player picks.
    // goal: a level of the map instead, and the item or card gone there for.
    void Leave(Destination destination, (int level, string wanted)? goal = null)
    {
        if (_leaving || _refill != null) return;
        var hunt = _match.Hunt;
        if (destination == Destination.Replay && hunt == null && !_match.Collection.CanAffordLevel(_match.LevelIndex))
        {
            Refill();
            return;
        }
        _leaving = true;
        if (destination == Destination.Replay && hunt != null) _replayHunt = System.Array.IndexOf(_config.hunts, hunt);
        else if (destination == Destination.Replay) _replayLevel = _match.LevelIndex;
        else if (hunt != null && destination == Destination.Home && goal == null) HomeView.RequestHuntsOnReturn();
        if (goal is var (level, wanted)) HomeView.RequestMapFor(level, wanted);
        else if (destination == Destination.Map) HomeView.RequestMapOnReturn(_match.Opened.Count == 1 ? _match.Opened[0] : -1);
        _match.Restart();
    }

    // What the battle gave, and only that: a player level it reached is shown, with its gifts, by the level-up popup, over
    // these once they have all landed.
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
        var gift = _config.deck.FirstOrDefault(c => c != null && c.id == _match.GrantedCard);
        if (gift != null) Give(RewardSlot.Of(gift));
        foreach (var prize in _match.PrizesWon) Give(RewardSlot.Of(prize, _config, prize.card, _match.Collection));
        foreach (var group in _match.ItemsWon.GroupBy(id => id))
            if (_match.Collection.Item(group.Key) is ItemDef item) Give(RewardSlot.Of(item, group.Count()));
        _prizesLanded = delay + .6f;
        if (_match.State == MatchState.Won) ShowLevelUp(_prizesLanded);
    }

    float _prizesLanded;   // seconds after the results come up

    // After a win, so many seconds from now, or when the popup opened meanwhile is closed. Left before that, the lobby shows it.
    void ShowLevelUp(float delay)
    {
        var cards = _match.Collection;
        if (cards.PlayerLevel <= cards.LevelShown) return;
        bool shown = false;
        _endScreen.schedule.Execute(() =>
        {
            if (_leaving || _refill != null) return;
            shown = true;
            _ui.ShowIn(_root, new LevelUpPopup(cards));
        }).StartingIn((long)(delay * 1000f)).Every(200).Until(() => shown || _leaving);
    }

    // After a defeat: the one thing worth doing now, why, and a button that leads to it. With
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
            TipKind.StoredChest => ("hud.tip.chest", "shop.open"),
            TipKind.ShopChest => ("hud.tip.shop", "shop.open"),
            _ => ("hud.tip.deck", "cards.editDeck")
        };
        if (tip.Card != null) Part(panel, "tip-picture").style.backgroundImage = CardPortrait.For(tip.Card);
        else Part(panel, "tip-chest").AddToClassList("icon--menu-chest");
        var words = Part(panel, "tip-words");
        Caption(words, tip.Card != null ? CardFace.NameOf(tip.Card) : L.Text("lobby.chests"), "tip-name");
        Caption(words, tip.Item == null ? L.Text(why) : L.Text(why, CardFace.ItemName(tip.Item, cards.Item(tip.Item).displayName)), "tip-why");
        var go = Kit.Button(L.Text(action), Kit.Role.Blue, Kit.Size.Large, () =>
        {
            // Over these results, as anywhere else: Back comes back to them.
            if (tip.Kind == TipKind.Deck) _pages.OpenCards(editDeck: true);
            else if (tip.Card == null && cards.StoredChests > 0) _pages.OpenStored();
            else if (tip.Card == null) _pages.OpenShop();
            else
            {
                var popup = _ui.Show<CardPopup>();
                popup?.Bind(tip.Card, cards, _config,
                    deck.Contains(tip.Card) ? deck : new System.Collections.Generic.List<CardDef> { tip.Card }, tip.Kind,
                    fight: (level, wanted) => { popup.Close(); Leave(Destination.Map, (level, wanted)); },
                    shop: _pages.OpenShop);
            }
        });
        panel.Add(go);
        panel.Add(GuideArrow.Aside(() => go));
    }

    void Refill()
    {
        if (_refill != null) return;
        _refill = new EnergyPopup(_match.Collection);
        var held = _endScreen.Q(className: "result-energy");
        held.style.visibility = Visibility.Hidden;   // the gems stand in its place meanwhile
        _refill.RegisterCallback<DetachFromPanelEvent>(e =>
        {
            if (e.target != _refill) return;
            _refill = null;
            held.style.visibility = StyleKeyword.Null;
        });
        _ui.ShowIn(_root, _refill);
    }
}
