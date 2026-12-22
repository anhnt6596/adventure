using System;
using System.Collections.Generic;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// One card up close, as a full-screen page (Docs/design/UI_DESIGN.md, Card detail): the page in the card's color grade, its
// picture on the left over the big grade code, its stars and shards with RANK UP (UNLOCK for a card not had yet)
// under it; on the right the LEVEL tab (level, what it does, its numbers now, LEVEL UP and the deck button) and the
// GEAR tab (the slots toward the next color, PROMOTE once all are in). Opened from HomeView by tapping a card; stays
// up while the player acts on it, the corner back button closing it.
//
// UXML/USS live next to this file and MUST be named CardPopup.* (the registry matches by file name). Fed with Bind
// after Show.
public class CardPopup : BasePopup
{
    const long BubbleMs = 2000;

    protected override EffectType AppearFx => EffectType.Fade;
    protected override bool CloseWhenClickBackground => false;

    readonly VisualElement _page, _rank, _stars, _levelRow, _stats, _levelActions, _bubble, _slots, _gearActions;
    readonly VisualElement _levelPage, _gearPage;
    readonly Button _levelTab, _gearTab;
    readonly Button _previous, _next;
    readonly ScrollView _levelScroll;
    List<CardDef> _sequence;
    int _index;
    RepeatClickManipulator _levelHold;
    readonly Label _grade, _level, _info, _gearNote;
    readonly Image _model;
    readonly PageHeader _header;
    IVisualElementScheduledItem _bubbleHide;
    bool _gearShown;
    Action _openShop;

    CardDef _card;
    CardCollection _cards;
    CardBattleConfig _config;

    public CardPopup(VisualElement root) : base(root)
    {
        _page = root.Q<VisualElement>("popup");
        _grade = root.Q<Label>("grade");
        _model = root.Q<Image>("model");
        _model.scaleMode = ScaleMode.ScaleToFit;
        _rank = root.Q<VisualElement>("rank");
        _stars = root.Q<VisualElement>("stars");
        _levelRow = root.Q<VisualElement>("level-row");
        _level = root.Q<Label>("level");
        _info = root.Q<Label>("info");
        _stats = root.Q<VisualElement>("stats");
        _levelActions = root.Q<VisualElement>("level-actions");
        _bubble = root.Q<VisualElement>("bubble");
        _bubble.pickingMode = PickingMode.Ignore;
        _bubble.Query().ForEach(e => e.pickingMode = PickingMode.Ignore);
        _slots = root.Q<VisualElement>("slots");
        _gearNote = root.Q<Label>("gear-note");
        _gearActions = root.Q<VisualElement>("gear-actions");
        _levelPage = root.Q<VisualElement>("level-page");
        _gearPage = root.Q<VisualElement>("gear-page");
        root.Q<VisualElement>("light").style.backgroundImage = new StyleBackground(Kit.Glow);
        root.Q<VisualElement>("model-light").style.backgroundImage = new StyleBackground(Kit.Glow);

        _levelTab = root.Q<Button>("level-tab");
        _gearTab = root.Q<Button>("gear-tab");
        foreach (var tab in new[] { _levelTab, _gearTab }) tab.RemoveFromClassList(Button.ussClassName);
        _levelTab.clicked += () => ShowTab(false);
        _gearTab.clicked += () => ShowTab(true);

        _levelScroll = root.Q<ScrollView>("level-scroll");
        _levelScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
        _levelScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        _levelScroll.contentViewport.AddManipulator(new DragScrollManipulator(_levelScroll));

        _header = new PageHeader("", () => { if (_cards != null) Root.Add(new EnergyPopup(_cards)); });
        _header.Q<Button>(className: "menu-button").clicked += () =>
        {
            if (HomeView.Current == null) return;
            Close();
            HomeView.Current?.OpenLobbyMenu();
        };
        _page.Add(_header);
        _page.Add(Kit.CornerBack(Close));
        _previous = AddArrow(-1);
        _next = AddArrow(1);
    }

    Button AddArrow(int direction)
    {
        var button = Kit.Button("", Kit.Role.Blue, Kit.Size.Icon, () => Step(direction));
        button.AddToClassList("detail__arrow");
        button.AddToClassList(direction < 0 ? "detail__arrow--previous" : "detail__arrow--next");
        Add(button, "detail__chevron");
        _page.Add(button);
        return button;
    }

    void Step(int direction)
    {
        int target = _index + direction;
        if (_sequence == null || _index < 0 || target < 0 || target >= _sequence.Count) return;
        _levelHold?.Cancel();
        _index = target;
        _card = _sequence[target];
        _bubbleHide?.Pause();
        _bubble.RemoveFromClassList("detail__bubble--shown");
        _levelScroll.scrollOffset = Vector2.zero;
        Refresh();
    }

    // openShop: where LEVEL UP goes when the player is short of Dog Coin.
    public void Bind(CardDef card, CardCollection cards, CardBattleConfig config, Action openShop, List<CardDef> sequence)
    {
        _levelHold?.Cancel();
        if (_cards != null) _cards.Changed -= Refresh;
        _card = card;
        _sequence = sequence;
        _index = sequence.FindIndex(entry => entry.id == card.id);
        _levelScroll.scrollOffset = Vector2.zero;
        _cards = cards;
        _config = config;
        _openShop = openShop;
        _header.Q<Button>(className: "menu-button").style.display =
            HomeView.Current == null ? DisplayStyle.None : DisplayStyle.Flex;
        _gearShown = false;
        _bubble.RemoveFromClassList("detail__bubble--shown");
        _cards.Changed += Refresh;
        Refresh();
    }

    public override void Close()
    {
        _levelHold?.Cancel();
        base.Close();
    }

    public override void OnHide()
    {
        _page.Q("card-reveal")?.RemoveFromHierarchy();
        _page.Q("item-sources")?.RemoveFromHierarchy();
        _levelHold?.Cancel();
        if (_cards != null) _cards.Changed -= Refresh;
        base.OnHide();
    }

    void Refresh()
    {
        if (_card == null) return;
        _previous.style.display = _index > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        _next.style.display = _index >= 0 && _index + 1 < _sequence.Count ? DisplayStyle.Flex : DisplayStyle.None;
        bool owned = _cards.Owns(_card.id);
        int step = _cards.Color(_card.id);

        foreach (var cls in new List<string>(_page.GetClasses()))
            if (cls.StartsWith("card--")) _page.RemoveFromClassList(cls);
        _page.AddToClassList(CardFace.GradeClass(_card, step));
        _grade.text = _card.ColorCode(step);

        _levelTab.text = L.Text("cards.level");
        _gearTab.text = L.Text("cards.gear");
        _levelRow.Q<Label>(className: "detail__level-key").text = _levelTab.text;
        _bubble.Q<Label>(className: "detail__bubble-text").text = L.Text("cards.cap");
        ShowTitle();
        var portrait = CardPortrait.For(_card);
        _model.image = portrait;
        _model.scaleMode = CardPortrait.HasIllustration(_card) ? ScaleMode.ScaleAndCrop : ScaleMode.ScaleToFit;
        _model.parent.EnableInClassList("detail__model--art", CardPortrait.HasIllustration(_card));
        _model.tintColor = owned ? Color.white : Color.gray;
        _model.style.display = portrait != null ? DisplayStyle.Flex : DisplayStyle.None;

        ShowRank(owned);
        ShowLevel(owned);
        ShowGear(owned);
        ShowTab(_gearShown);
    }

    // The name, then the cost on the meat, or the passive tag for a card never played.
    void ShowTitle()
    {
        _header.Title = CardFace.NameOf(_card).ToUpperInvariant();
        _header.Show(_cards);
        _header.TitleExtra.Clear();
        if (CardFace.HasCost(_card))
        {
            var meat = new VisualElement();
            meat.AddToClassList("icon--meat");
            meat.AddToClassList("detail__cost");
            var cost = new Label(_cards.CostOf(_card).ToString());
            cost.AddToClassList("detail__cost-text");
            meat.Add(cost);
            _header.TitleExtra.Add(meat);
        }
        else
        {
            var tag = new Label(L.Text("cards.passive"));
            tag.AddToClassList("detail__tag");
            _header.TitleExtra.Add(tag);
        }
    }

    // The earned stars only, then the shards toward the next one (or unlocking), or MAX at the top.
    void ShowRank(bool owned)
    {
        _stars.Clear();
        int stars = owned ? _cards.Rank(_card.id) : Mathf.Max(1, _card.startStars);
        for (int i = 0; i < stars; i++)
        {
            var star = new VisualElement();
            star.AddToClassList("detail__star");
            var shade = new VisualElement();
            shade.AddToClassList("detail__star-shade");
            star.Add(shade);
            _stars.Add(star);
        }
        while (_rank.childCount > 1) _rank.RemoveAt(1);

        int have = _cards.Shards(_card.id);
        VisualElement bar;
        Button button = null;
        if (!owned)
        {
            int need = _cards.UnlockShards(_card);
            bar = CardFace.ShardBar(have, need);
            if (have >= need)
            {
                button = Kit.Button(L.Text("cards.unlock"), Kit.Role.Green, Kit.Size.Large, () =>
                {
                    if (_cards.CanUnlock(_card)) CardFace.Unlock(_page, _card, _cards);
                    else { Close(); _openShop?.Invoke(); }
                });
                if (_config.unlockCoins > 0)
                    Kit.Price(button, L.Text("cards.unlock"), "icon--coin", _config.unlockCoins, !_cards.CanUnlock(_card));
            }
        }
        else if (_cards.NextRankShards(_card, out int need))
        {
            bar = CardFace.ShardBar(have, need);
            if (_cards.CanRankUp(_card)) button = Kit.Button(L.Text("cards.rankUp"), Kit.Role.Green, Kit.Size.Large, () =>
            {
                if (!_cards.CanRankUp(_card)) return;
                _cards.RankUp(_card);
                CardFace.Celebrate(_page, _card, _cards, CardFace.Reward.Rank);
            });
        }
        else bar = CardFace.ShardBar(0, 0);
        bar.AddToClassList("detail__bar");
        var progress = new VisualElement { pickingMode = PickingMode.Ignore };
        progress.AddToClassList("detail__progress");
        progress.Add(bar);
        var badge = new VisualElement { pickingMode = PickingMode.Ignore };
        badge.AddToClassList("detail__mini-card");
        progress.Add(badge);
        _rank.Add(progress);
        if (button == null) return;
        button.AddToClassList("detail__rank-button");
        if (owned) button.AddToClassList("detail__rank-up");
        Kit.Invite(button);
        _rank.Add(button);
    }

    void ShowLevel(bool owned)
    {
        _levelRow.style.display = owned ? DisplayStyle.Flex : DisplayStyle.None;
        _level.text = _cards.Level(_card.id).ToString();
        var stats = new List<(string name, string value)>();
        string info = Describe(stats);
        _info.text = info;
        _info.style.display = string.IsNullOrEmpty(info) ? DisplayStyle.None : DisplayStyle.Flex;
        _stats.Clear();
        foreach (var (name, value) in stats)
        {
            var row = new VisualElement();
            row.AddToClassList("detail__stat");
            var n = new Label(name);
            n.AddToClassList("detail__stat-name");
            n.AddToClassList("body-text");
            row.Add(n);
            var v = new Label(value);
            v.AddToClassList("detail__stat-value");
            row.Add(v);
            _stats.Add(row);
        }

        if (_levelHold?.IsPressing == true && owned && _cards.CanUpgrade(_card)
            && _cards.NextCost(_card, out int price))
        {
            _levelActions.Q<Label>(className: "btn__amount").text = price.ToString();
            return;
        }
        _levelHold?.Cancel();
        _levelHold = null;
        _levelActions.Clear();
        if (!owned) return;
        if (_card.kind == CardKind.Admiral || _cards.CanEquipCard(_card)) _levelActions.Add(DeckButton());
        _levelActions.Add(LevelButton());
    }

    // Into the deck or out of it; an admiral takes the deck's admiral slot instead.
    Button DeckButton()
    {
        bool inDeck = _cards.InDeck(_card.id);
        bool admiral = _card.kind == CardKind.Admiral;
        bool full = !inDeck && !admiral && _cards.Deck.Count >= _cards.DeckSize;
        string text = admiral ? (inDeck ? L.Text("cards.activeAdmiral") : L.Text("cards.selectAdmiral"))
            : inDeck ? L.Text("cards.remove") : full ? L.Text("cards.full") : L.Text("cards.add");
        bool live = !full && !(admiral && inDeck);
        var b = Kit.Button(text, live ? Kit.Role.Blue : Kit.Role.Grey, Kit.Size.Large, () => _cards.ToggleDeck(_card.id));
        b.SetEnabled(live);
        return b;
    }

    // LEVEL UP with its Dog Coin price. At the player's level it is grey and only explains why; short of Dog Coin
    // the price turns red and the tap opens the shop.
    Button LevelButton()
    {
        if (!_cards.LevelCost(_card, out int coins))
        {
            var max = Kit.Button(L.Text("cards.maxLevel"), Kit.Role.Grey, Kit.Size.Large);
            max.SetEnabled(false);
            return max;
        }
        bool capped = !_cards.NextCost(_card, out _);
        if (!capped && _cards.CanUpgrade(_card))
        {
            var upgrade = Kit.Button("", Kit.Role.Green, Kit.Size.Large);
            Kit.Price(upgrade, L.Text("cards.levelUp"), "icon--coin", coins, false);
            _levelHold = new RepeatClickManipulator(() =>
            {
                if (!_cards.CanUpgrade(_card) || _gearShown || !Application.isFocused)
                {
                    _levelHold?.Cancel();
                    return;
                }
                _cards.Upgrade(_card);
            }, delayMs: 400, intervalMs: 160);
            upgrade.AddManipulator(_levelHold);
            return upgrade;
        }
        var b = Kit.Button("", capped ? Kit.Role.Grey : Kit.Role.Green, Kit.Size.Large, () =>
        {
            if (capped) ShowBubble();
            else if (_cards.CanUpgrade(_card)) _cards.Upgrade(_card);
            else
            {
                Close();
                _openShop?.Invoke();
            }
        });
        Kit.Price(b, L.Text("cards.levelUp"), "icon--coin", coins, !capped && _cards.DogCoins < coins);
        return b;
    }

    void ShowBubble()
    {
        _bubble.AddToClassList("detail__bubble--shown");
        _bubbleHide?.Pause();
        _bubbleHide = _bubble.schedule.Execute(() => _bubble.RemoveFromClassList("detail__bubble--shown")).StartingIn(BubbleMs);
    }

    // The slots toward the card's next color, each showing its item: in, or under a veil with EQUIP when the player
    // holds one (a tap puts it in) or FIND when not. PROMOTE once all are in.
    void ShowGear(bool owned)
    {
        _slots.Clear();
        _gearActions.Clear();
        var step = _cards.NextColor(_card);
        var header = _gearPage.Q("gear-header");
        header.style.display = step == null ? DisplayStyle.None : DisplayStyle.Flex;
        string note = _card.colors == null || _card.colors.Length == 0 ? L.Text("cards.noGear")
            : step == null ? L.Text("cards.maxGear")
            : !owned ? L.Text("cards.unlockGear")
            : null;
        _gearNote.text = note ?? "";
        _gearNote.style.display = note != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (step == null) return;

        _slots.EnableInClassList("detail__slots--four", step.items.Length == 4);
        int equipped = 0, available = 0;
        var stock = new Dictionary<string, int>();
        for (int s = 0; s < step.items.Length; s++)
        {
            int slot = s;
            string id = step.items[s];
            bool slotted = _cards.Slotted(_card.id, s);
            var view = new VisualElement();
            view.AddToClassList("gear-slot");
            view.EnableInClassList("gear-slot--in", slotted);
            if (slotted) equipped++;
            var itemDef = _cards.Item(id);
            bool hasIcon = CardFace.HasItemArt(itemDef);
            if (hasIcon) CardFace.ApplyItemArt(Add(view, "gear-slot__icon"), itemDef);
            else
            {
                var name = new Label(CardFace.ItemName(id, _cards.Item(id)?.displayName ?? id)) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("gear-slot__name");
                name.AddToClassList("body-text");
                view.Add(name);
            }
            if (!slotted && owned)
            {
                view.EnableInClassList("gear-slot--text", !hasIcon);
                bool held = _cards.CanSlot(_card, slot);
                if (held)
                {
                    if (!stock.ContainsKey(id)) stock[id] = _cards.Items(id);
                    if (stock[id]-- > 0) available++;
                }
                view.EnableInClassList("gear-slot--ready", held);
                var veil = Add(view, "gear-slot__veil");
                var mark = Add(veil, "gear-mark");
                Add(mark, held ? "gear-plus" : "detail__chevron");
                if (held) Add(mark, "gear-plus-bar");
                var action = new Label(held ? L.Text("cards.equip") : L.Text("cards.find")) { pickingMode = PickingMode.Ignore };
                action.AddToClassList("gear-slot__action");
                veil.Add(action);
                if (held) view.RegisterCallback<ClickEvent>(_ => _cards.Slot(_card, slot));
                else view.RegisterCallback<ClickEvent>(_ => ShowSources(id));
            }
            _slots.Add(view);
        }

        header.Q<Label>("gear-title").text = L.Text("cards.equipment");
        header.Q<Label>("gear-count").text = $"{equipped}/{step.items.Length}";
        if (!owned) return;
        if (!_cards.CanPromote(_card))
        {
            _gearNote.text = available > 0
                ? L.Text(available == 1 ? "cards.readyOne" : "cards.readyMany", available)
                : L.Text("cards.missing", step.items.Length - equipped);
            _gearNote.style.display = DisplayStyle.Flex;
            return;
        }
        var promote = Kit.Button(L.Text("cards.promote"), Kit.Role.Green, Kit.Size.Large, () =>
        {
            if (!_cards.CanPromote(_card)) return;
            _cards.Promote(_card);
            CardFace.Celebrate(_page, _card, _cards, CardFace.Reward.Promote);
        });
        Kit.Invite(promote);
        _gearActions.Add(promote);
    }

    void ShowSources(string id)
    {
        var item = _cards.Item(id);
        var overlay = new VisualElement { name = "item-sources" };
        overlay.AddToClassList("gear-overlay");
        var panel = new VisualElement();
        panel.AddToClassList("gear-sources");
        overlay.Add(panel);
        panel.Add(new Label(CardFace.ItemName(id, item?.displayName ?? id)));
        var levels = new List<int>();
        for (int i = 0; i < _config.levels.Length; i++)
        {
            var drops = _config.levels[i]?.itemDrops;
            if (drops != null && Array.Exists(drops, d => d.item == id && d.chance > 0))
                levels.Add(i + 1);
        }
        var scroll = new ScrollView();
        scroll.contentViewport.AddManipulator(new DragScrollManipulator(scroll));
        panel.Add(scroll);
        void Line(string text)
        {
            var label = new Label(text);
            label.AddToClassList("body-text");
            scroll.Add(label);
        }
        if (levels.Count > 0) Line(L.Text("cards.dropStages", string.Join(", ", levels)));
        if (item?.recipe != null && item.recipe.Length > 0)
        {
            Line(L.Text("cards.recipe"));
            foreach (var part in item.recipe)
                Line($"{CardFace.ItemName(part.item, _cards.Item(part.item)?.displayName ?? part.item)}   {_cards.Items(part.item)}/{part.count}");
            bool can = _cards.CanCraft(id);
            var craft = Kit.Button("", can ? Kit.Role.Green : Kit.Role.Grey, Kit.Size.Large, () =>
            {
                overlay.RemoveFromHierarchy();
                _cards.Craft(id);
            });
            Kit.Price(craft, L.Text("cards.craft"), "icon--coin", item.recipeCoins, _cards.DogCoins < item.recipeCoins);
            craft.SetEnabled(can);
            panel.Add(craft);
        }
        else if (levels.Count == 0) Line(L.Text("cards.noDrop"));
        panel.Add(Kit.Button(L.Text("cards.close"), Kit.Role.Blue, Kit.Size.Medium, overlay.RemoveFromHierarchy));
        overlay.RegisterCallback<ClickEvent>(evt =>
        {
            evt.StopPropagation();
            if (evt.target == overlay) overlay.RemoveFromHierarchy();
        });
        _page.Add(overlay);
    }

    void ShowTab(bool gear)
    {
        if (gear) _levelHold?.Cancel();
        _gearShown = gear;
        _levelPage.EnableInClassList("detail__tab-page--on", !gear);
        _gearPage.EnableInClassList("detail__tab-page--on", gear);
        _levelTab.EnableInClassList("detail__tab--on", !gear);
        _gearTab.EnableInClassList("detail__tab--on", gear);
    }

    static VisualElement Add(VisualElement parent, string cls)
    {
        var e = new VisualElement { pickingMode = PickingMode.Ignore };
        e.AddToClassList(cls);
        parent.Add(e);
        return e;
    }

    // What the card does: a line or two of what it is, and its numbers at its level and gear now. An admiral's are
    // its skill's.
    string Describe(List<(string name, string value)> stats) => _card.kind == CardKind.Admiral
        ? Lines(L.Text("cards.admiralSkill"), Describe(_card.AsSkill(), stats))
        : Describe(_card, stats);

    string Describe(CardDef card, List<(string name, string value)> stats)
    {
        int level = Mathf.Max(1, _cards.Level(card.id));
        float boost = card.StatsAt(level) * (1f + _cards.GearStats(card));
        switch (card.kind)
        {
            case CardKind.Troop:
                stats.Add((L.Text("cards.troops"), card.troop.count.ToString()));
                stats.Add((L.Text("cards.health"), $"{card.troop.hp * boost:0}"));
                stats.Add((L.Text("cards.damage"), $"{card.troop.damage * boost:0}"));
                stats.Add((L.Text("cards.interval"), $"{card.troop.attackInterval:0.##}s"));
                stats.Add((L.Text("cards.range"), $"{card.troop.range:0.##}"));
                stats.Add((L.Text("cards.speed"), $"{card.troop.speed:0.##}"));
                stats.Add((L.Text("cards.armor"), $"{card.troop.armor:0.##}"));
                return null;
            case CardKind.Shooter:
                stats.Add((L.Text("cards.health"), $"{card.shooter.structure.hp * boost:0}"));
                stats.Add((L.Text("cards.damage"), $"{card.shooter.damage * boost:0}"));
                stats.Add((L.Text("cards.range"), $"{card.shooter.range:0.##}"));
                stats.Add((L.Text("cards.charge"), $"{card.shooter.charge:0.##}s"));
                return L.Text("cards.shooterInfo");
            case CardKind.Wind:
                stats.Add((L.Text("cards.strength"), $"{card.wind.strength * boost:0.##}"));
                stats.Add((L.Text("cards.duration"), $"{card.wind.seconds:0.##}s"));
                return L.Text("cards.windInfo");
            case CardKind.Barrier:
                stats.Add((L.Text("cards.wallHealth"), $"{card.barrier.structure.hp * boost:0}"));
                stats.Add((L.Text("cards.wallLength"), card.barrier.length.ToString()));
                return L.Text("cards.wallInfo");
            case CardKind.Camp:
                stats.Add((L.Text("cards.health"), $"{card.camp.troop.hp * boost:0}"));
                stats.Add((L.Text("cards.damage"), $"{card.camp.troop.damage * boost:0}"));
                return L.Text("cards.camp", card.camp.interval.ToString("0.#"));
            case CardKind.Roller:
                stats.Add((L.Text("cards.damageEach"), $"{card.roller.damage * boost:0}"));
                return L.Text("cards.roller");
            case CardKind.Tower:
                var tower = Array.Find(_config.towers, t => t != null && t.id == card.tower)?.stats;
                if (tower == null) return L.Text("cards.tower");
                float critEvery = card.CritEveryAt(level), reach = card.RangeAt(level);
                stats.Add((L.Text("cards.health"), $"{tower.structure.hp * boost:0}"));
                stats.Add((tower.burst > 1 ? L.Text("cards.volley") : L.Text("cards.damage"),
                    $"{tower.damage * boost:0}" + (tower.burst > 1 ? $" x{tower.burst}" : "")));
                if (reach != 1f) stats.Add((L.Text("cards.range"), $"+{reach - 1f:P0}"));
                if (critEvery > 0f) stats.Add((L.Text("cards.crit"), $"{critEvery:0.#}s, {card.critDamage:0.#}x"));
                return L.Text("cards.tower");
            case CardKind.Fishing:
                float twice = card.Perk(level, PerkKind.DoubleYield);
                stats.Add((L.Text("cards.cooldown"), $"{card.CooldownAt(level):0.##}s"));
                return Lines(L.Text("cards.fishingSpot", CardFace.NameOf(card)),
                    L.Text("cards.fish", _config.fishMeat,
                        (_config.fishInterval * (1f - card.Perk(level, PerkKind.Interval))).ToString("0.##")),
                    twice > 0f ? L.Text("cards.double", twice.ToString("P0")) : null);
            case CardKind.Passive:
                if (card.ArmorUpAt(level) > 0)
                    stats.Add((L.Text("cards.armor"), $"+{card.ArmorUpAt(level):0.##}"));
                return Lines(L.Text("cards.passiveInfo"),
                    !string.IsNullOrEmpty(card.baseCamp) ? L.Text("cards.camp", card.camp.interval.ToString("0.#")) : null,
                    card.startGold > 0 ? L.Text("cards.gold", card.StartGoldAt(level)) : null,
                    card.giantBone > 0f ? L.Text("cards.giant", card.GiantBoneAt(level).ToString("P0"),
                        card.GiantBoneDamageAt(level).ToString("0.##")) : null,
                    card.treasureEvery > 0f ? L.Text("cards.treasure", card.TreasureEveryAt(level).ToString("0.#"),
                        card.treasureGoldMin + card.TreasureGoldAt(level), card.treasureGoldMax + card.TreasureGoldAt(level)) : null,
                    card.poison > 0f ? L.Text("cards.poison", card.poisonSeconds.ToString("0.#"), card.PoisonAt(level).ToString("0.##%")) : null,
                    card.GarrisonAt(level) > 0 ? L.Text("cards.garrison", card.GarrisonAt(level),
                        string.Join(", ", Array.ConvertAll(card.garrisonAt, threshold => threshold.ToString("P0")))) : null,
                    card.BaseHealthAt(level) > 0f ? L.Text("cards.base", card.BaseHealthAt(level).ToString("P0")) : null);
            case CardKind.Artillery:
            {
                int color = _cards.Color(card.id);
                int shrapnel = Mathf.RoundToInt(card.ColorPerk(color, PerkKind.Shrapnel));
                float smoke = card.ColorPerk(color, PerkKind.Smoke);
                stats.Add((L.Text("cards.damage"), $"{card.artillery.damage * boost:0}"));
                if (shrapnel > 0) stats.Add((L.Text("cards.shrapnel"), $"{shrapnel} x {card.artillery.shrapnelDamage * boost:0}"));
                if (smoke > 0f) stats.Add((L.Text("cards.smoke"), $"{smoke:0.#}s, {card.artillery.smokeDps * boost:0}/s"));
                return L.Text("cards.shell");
            }
            case CardKind.IceRain:
                stats.Add((L.Text("cards.freeze"), $"{card.frost.freeze * boost:0.##}s"));
                stats.Add((L.Text("cards.frozenDamage"), $"+{card.frost.extraDamage:P0}"));
                return L.Text("cards.iceRain");
            case CardKind.Guard:
                return L.Text("cards.guard");
            default:
                return null;
        }
    }

    static string Lines(params string[] lines) => string.Join("\n", Array.FindAll(lines, l => !string.IsNullOrEmpty(l)));
}
