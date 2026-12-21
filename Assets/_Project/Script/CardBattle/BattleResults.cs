using System.Linq;
using Core.UI;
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

    void ShowResults()
    {
        Time.timeScale = 1;
        _fast = false;
        _match.Paused = false;
        bool won = _match.State == MatchState.Won;
        var cards = _match.Collection;
        _root.Clear();
        _root.pickingMode = PickingMode.Position;
        _root.AddToClassList(won ? "victory" : "defeat");
        var glow = Part(_root, "result-glow");
        glow.style.backgroundImage = Kit.Glow;
        if (won)
        {
            var rays = Part(_root, "rays");
            rays.generateVisualContent += ctx =>
            {
                var painter = ctx.painter2D;
                painter.fillColor = new Color(1, 1, 0.8f, 0.1f);
                for (int i = 0; i < 18; i++)
                {
                    float a = i * Mathf.PI / 9;
                    painter.BeginPath();
                    painter.MoveTo(rays.contentRect.center);
                    painter.LineTo(rays.contentRect.center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1800);
                    painter.LineTo(rays.contentRect.center + new Vector2(Mathf.Cos(a + .14f), Mathf.Sin(a + .14f)) * 1800);
                    painter.ClosePath();
                    painter.Fill();
                }
            };
            rays.schedule.Execute(() => rays.style.rotate = new Rotate(Angle.Degrees(Time.unscaledTime * 7.2f))).Every(32);
        }
        var weather = Part(_root, "result-weather");
        weather.StretchToParentSize();
        weather.generateVisualContent += ctx =>
        {
            var painter = ctx.painter2D;
            painter.fillColor = won ? new Color(1, .95f, .57f, .85f) : new Color(.7f, .85f, 1, .4f);
            var bounds = weather.contentRect;
            for (int i = 0; i < 48; i++)
            {
                float t = Mathf.Repeat(Time.unscaledTime / (won ? 3 : 1.15f) + i * .37f, 1);
                float x = bounds.width * Mathf.Repeat(i * .71f - (won ? 0 : .22f) * t, 1);
                var pos = new Vector2(x, bounds.height * (won ? 1 - t : t));
                float r = 5 + i % 9;
                painter.BeginPath();
                painter.MoveTo(pos);
                painter.LineTo(pos + (won ? new Vector2(r * .45f, r) : new Vector2(4, 0)));
                painter.LineTo(pos + (won ? new Vector2(0, 2 * r) : new Vector2(-12, 38)));
                painter.LineTo(pos + (won ? new Vector2(-r * .45f, r) : new Vector2(-16, 38)));
                painter.ClosePath();
                painter.Fill();
            }
        };
        weather.schedule.Execute(weather.MarkDirtyRepaint).Every(40);
        _safe.Clear();
        _root.Add(_safe);
        _endScreen = Part(_safe, "result");
        _endScreen.StretchToParentSize();
        var ribbon = Part(_endScreen, "ribbon");
        Part(ribbon, "ribbon-tail");
        Caption(ribbon, L.Text(won ? "hud.victory" : "hud.defeat"), "ribbon-title");
        Part(ribbon, "ribbon-tail");
        if (won && !_match.Training)
        {
            var stars = Part(_endScreen, "result-stars");
            for (int i = 0; i < 3; i++)
            {
                var star = Part(stars, "result-star");
                star.EnableInClassList("middle", i == 1);
                star.style.rotate = new Rotate(Angle.Degrees((i - 1) * 12));
                if (i >= _match.StarsWon) star.style.unityBackgroundImageTintColor = new Color(.28f, .28f, .4f);
                else
                {
                    star.style.scale = new Scale(Vector3.one * .1f);
                    star.schedule.Execute(() => star.style.scale = new Scale(Vector3.one)).StartingIn(120 + 160 * i);
                }
            }
        }
        else if (!won)
        {
            var boat = Part(_endScreen, "adrift");
            boat.schedule.Execute(() => boat.style.translate = new Translate(0, 9 * Mathf.Sin(Time.unscaledTime * 2))).Every(32);
        }

        string title = _match.Training ? L.Text(_match.Intro ? "hud.intro" : "hud.training")
            : L.Text(_match.FirstClear ? "hud.first" : "hud.stage", _match.LevelIndex + 1);
        Caption(_endScreen, title, "result-stage");
        if (!_match.Training)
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
        if (_match.Training) return;
        Kit.Price(replay, L.Text("hud.replay"), "icon--energy", cards.EnergyCost(_match.LevelIndex), false);
        var price = replay.Q<Label>(className: "btn__amount");
        var energy = Kit.Button("", Kit.Role.Blue, Kit.Size.Medium, Refill);
        energy.AddToClassList("result-energy");
        _endScreen.Add(energy);
        Part(energy, "icon--energy");
        var held = Caption(energy, "", "energy-held");
        Caption(energy, "+", "energy-plus");
        void Refresh()
        {
            held.text = $"{cards.Energy}/{cards.EnergyMax}";
            price.EnableInClassList("btn__amount--short", !cards.CanAffordLevel(_match.LevelIndex));
        }
        Refresh();
        energy.schedule.Execute(Refresh).Every(500);
    }

    enum Destination { Home, Replay, Shop }

    void Leave(Destination destination)
    {
        if (_leaving || _refill != null) return;
        if (destination == Destination.Replay && !_match.Training && !_match.Collection.CanAffordLevel(_match.LevelIndex))
        {
            Refill();
            return;
        }
        _leaving = true;
        if (destination == Destination.Replay) _replayLevel = _match.LevelIndex;
        if (destination == Destination.Shop) HomeView.RequestShopOnReturn();
        _match.Restart();
    }

    void ShowPrizes()
    {
        var scroll = new ScrollView(ScrollViewMode.Horizontal);
        scroll.AddToClassList("prize-scroll");
        scroll.contentContainer.AddToClassList("prize-row");
        scroll.contentContainer.RegisterCallback<GeometryChangedEvent>(e =>
        {
            scroll.contentContainer.style.justifyContent = e.newRect.width > scroll.contentViewport.layout.width + 1
                ? Justify.FlexStart : Justify.Center;
        });
        _endScreen.Add(scroll);
        void PrizeTile(string icon, int amount, string name = null, CardDef portrait = null, ItemDef item = null)
        {
            if (amount <= 0) return;
            var tile = Part(scroll.contentContainer, "result-prize");
            tile.AddToClassList("reward-" + icon);
            if (icon == "xp") Caption(tile, "XP", "prize-xp");
            else if (CardFace.HasItemArt(item)) CardFace.ApplyItemArt(Part(tile, "prize-art"), item);
            else if (portrait != null || name == null || icon == "chest")
            {
                var art = Part(tile, "prize-art");
                if (portrait != null) art.style.backgroundImage = CardPortrait.For(portrait);
                else art.AddToClassList("icon--" + icon);
            }
            if (name != null)
            {
                tile.AddToClassList("named-prize");
                Caption(tile, name, "body-text");
            }
            Caption(tile, "+" + amount, "prize-amount");
        }
        void Chest(string id, int amount) => PrizeTile("chest", amount,
            id == "basic" || id == "tower" ? L.Text("hud.chest." + id) : _config.chests.FirstOrDefault(c => c != null && c.id == id)?.displayName);
        void Card(string id, int amount, bool gift)
        {
            var def = _config.deck.FirstOrDefault(c => c != null && c.id == id);
            if (def != null) PrizeTile("card", amount, L.Text(gift ? "hud.card" : "hud.shards", CardFace.NameOf(def)), def);
        }
        PrizeTile("coin", _match.DogCoinsWon);
        PrizeTile("gem", _match.GemsWon);
        PrizeTile("xp", _match.XpWon);
        if (_match.GrantedChest != null) Chest(_match.GrantedChest.id, 1);
        if (_match.GrantedCard != null) Card(_match.GrantedCard, 1, true);
        foreach (var (prize, card) in _match.FirstWinPrizes.Concat(_match.LevelRewards))
        {
            switch (prize.kind)
            {
                case PrizeKind.DogCoin: PrizeTile("coin", prize.amount); break;
                case PrizeKind.Gems: PrizeTile("gem", prize.amount); break;
                case PrizeKind.Chest: Chest(prize.chest, prize.amount); break;
                default: if (card != null) Card(card, prize.amount, false); break;
            }
        }
        foreach (var group in _match.ItemsWon.GroupBy(id => id))
        {
            var item = _match.Collection.Item(group.Key);
            PrizeTile("item", group.Count(), CardFace.ItemName(group.Key, item?.displayName ?? group.Key), item: item);
        }
        if (_match.PlayerLevelsGained > 0)
            PrizeTile("level", _match.PlayerLevelsGained, L.Text("hud.level", _match.Collection.PlayerLevel));
    }

    void ShowTip()
    {
        var cards = _match.Collection;
        var deck = cards.Deck.Append(cards.Admiral)
            .Select(id => _config.deck.FirstOrDefault(c => c != null && c.id == id)).Where(c => c != null).ToList();
        var tip = Part(_endScreen, "result-tip");
        bool Suggest(System.Func<CardDef, bool> eligible, string key)
        {
            var card = deck.FirstOrDefault(eligible);
            if (card == null) return false;
            Part(tip, "tip-picture").style.backgroundImage = CardPortrait.For(card);
            Caption(tip, CardFace.NameOf(card), "body-text");
            tip.Add(Kit.Button(L.Text(key), Kit.Role.Blue, Kit.Size.Large, () =>
                _ui.Show<CardPopup>()?.Bind(card, cards, _config, () => Leave(Destination.Shop), deck)));
            return true;
        }
        if (Suggest(c => Enumerable.Range(0, cards.NextColor(c)?.items?.Length ?? 0).Any(s => cards.CanSlot(c, s)), "cards.equip")
            || Suggest(cards.CanPromote, "cards.promote") || Suggest(cards.CanRankUp, "cards.rankUp")
            || Suggest(cards.CanUpgrade, "cards.levelUp")) return;
        string hint = deck.Any(c => c.kind == CardKind.Artillery || c.kind == CardKind.Admiral && c.skill == CardKind.Artillery)
            ? "hud.aim" : deck.Count(c => c.kind == CardKind.Troop) >= 2 ? "hud.group" : "hud.upgrade";
        Caption(tip, L.Text(hint), "body-text");
    }

    void Refill()
    {
        if (_refill != null) return;
        _refill = new EnergyPopup(_match.Collection);
        _refill.RegisterCallback<DetachFromPanelEvent>(_ => _refill = null);
        _root.Add(_refill);
    }
}
