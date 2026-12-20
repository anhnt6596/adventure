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

        var scroll = root.Q<ScrollView>("level-scroll");
        scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
        scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
        scroll.contentViewport.AddManipulator(new DragScrollManipulator(scroll));

        _header = new PageHeader("", () => { if (_cards != null) Root.Add(new EnergyPopup(_cards)); });
        _page.Add(_header);
        _page.Add(Kit.CornerBack(Close));
    }

    // openShop: where LEVEL UP goes when the player is short of Dog Coin.
    public void Bind(CardDef card, CardCollection cards, CardBattleConfig config, Action openShop)
    {
        if (_cards != null) _cards.Changed -= Refresh;
        _card = card;
        _cards = cards;
        _config = config;
        _openShop = openShop;
        _gearShown = false;
        _bubble.RemoveFromClassList("detail__bubble--shown");
        _cards.Changed += Refresh;
        Refresh();
    }

    public override void OnHide()
    {
        if (_cards != null) _cards.Changed -= Refresh;
        base.OnHide();
    }

    void Refresh()
    {
        if (_card == null) return;
        bool owned = _cards.Owns(_card.id);
        int step = _cards.Color(_card.id);

        foreach (var cls in new List<string>(_page.GetClasses()))
            if (cls.StartsWith("card--")) _page.RemoveFromClassList(cls);
        _page.AddToClassList(CardFace.GradeClass(_card, step));
        _grade.text = _card.ColorCode(step);

        ShowTitle();
        var portrait = CardPortrait.For(_card);
        _model.image = portrait;
        _model.style.display = portrait != null ? DisplayStyle.Flex : DisplayStyle.None;

        ShowRank(owned);
        ShowLevel(owned);
        ShowGear(owned);
        ShowTab(_gearShown);
    }

    // The name, then the cost on the meat, or the passive tag for a card never played.
    void ShowTitle()
    {
        _header.Title = _card.displayName.ToUpperInvariant();
        _header.Show(_cards);
        _header.TitleExtra.Clear();
        if (CardFace.HasCost(_card))
        {
            var meat = new VisualElement();
            meat.AddToClassList("icon--meat");
            meat.AddToClassList("detail__cost");
            var cost = new Label(_card.CostAt(Mathf.Max(1, _cards.Level(_card.id))).ToString());
            cost.AddToClassList("detail__cost-text");
            meat.Add(cost);
            _header.TitleExtra.Add(meat);
        }
        else
        {
            var tag = new Label("PASSIVE");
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
            if (have >= need) button = Kit.Button("UNLOCK", Kit.Role.Green, Kit.Size.Large, () => _cards.Unlock(_card));
        }
        else if (_cards.NextRankShards(_card, out int need))
        {
            bar = CardFace.ShardBar(have, need);
            if (_cards.CanRankUp(_card)) button = Kit.Button("RANK UP", Kit.Role.Green, Kit.Size.Large, () => _cards.RankUp(_card));
        }
        else bar = CardFace.ShardBar(0, 0);
        bar.AddToClassList("detail__bar");
        _rank.Add(bar);
        if (button == null) return;
        button.AddToClassList("detail__rank-button");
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

        _levelActions.Clear();
        if (!owned) return;
        _levelActions.Add(DeckButton());
        _levelActions.Add(LevelButton());
    }

    // Into the deck or out of it; an admiral takes the deck's admiral slot instead.
    Button DeckButton()
    {
        bool inDeck = _cards.InDeck(_card.id);
        bool admiral = _card.kind == CardKind.Admiral;
        bool full = !inDeck && !admiral && _cards.Deck.Count >= _cards.DeckSize;
        string text = admiral ? (inDeck ? "YOUR ADMIRAL" : "MAKE ADMIRAL")
            : inDeck ? "REMOVE" : full ? "DECK IS FULL" : "ADD TO DECK";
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
            var max = Kit.Button("MAX LEVEL", Kit.Role.Grey, Kit.Size.Large);
            max.SetEnabled(false);
            return max;
        }
        bool capped = !_cards.NextCost(_card, out _);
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
        Kit.Price(b, "LEVEL UP", "icon--coin", coins, !capped && _cards.DogCoins < coins);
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
        string note = _card.colors == null || _card.colors.Length == 0 ? "This card takes no gear."
            : step == null ? "Top color reached."
            : !owned ? "Unlock this card to put gear in."
            : null;
        _gearNote.text = note ?? "";
        _gearNote.style.display = note != null ? DisplayStyle.Flex : DisplayStyle.None;
        if (step == null) return;

        for (int s = 0; s < step.items.Length; s++)
        {
            int slot = s;
            string id = step.items[s];
            bool slotted = _cards.Slotted(_card.id, s);
            var view = new VisualElement();
            view.AddToClassList("gear-slot");
            view.EnableInClassList("gear-slot--in", slotted);
            if (slotted) Add(view, "gear-slot__strip");
            var icon = _cards.Item(id)?.icon;
            if (icon != null) Add(view, "gear-slot__icon").style.backgroundImage = new StyleBackground(icon);
            else
            {
                var name = new Label(_cards.Item(id)?.displayName ?? id) { pickingMode = PickingMode.Ignore };
                name.AddToClassList("gear-slot__name");
                name.AddToClassList("body-text");
                view.Add(name);
            }
            if (!slotted && owned)
            {
                bool held = _cards.Items(id) > 0;
                var veil = Add(view, "gear-slot__veil");
                var action = new Label(held ? "EQUIP" : "FIND") { pickingMode = PickingMode.Ignore };
                action.AddToClassList("gear-slot__action");
                veil.Add(action);
                if (held) view.RegisterCallback<ClickEvent>(_ => _cards.Slot(_card, slot));
            }
            _slots.Add(view);
        }

        if (!_cards.CanPromote(_card)) return;
        var promote = Kit.Button("PROMOTE", Kit.Role.Green, Kit.Size.Large, () => _cards.Promote(_card));
        Kit.Invite(promote);
        _gearActions.Add(promote);
    }

    void ShowTab(bool gear)
    {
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
        ? Lines("Admiral: its skill is always at hand in battle, free, cooldown only", Describe(_card.AsSkill(), stats))
        : Describe(_card, stats);

    string Describe(CardDef card, List<(string name, string value)> stats)
    {
        int level = Mathf.Max(1, _cards.Level(card.id));
        float boost = card.StatsAt(level) * (1f + _cards.GearStats(card));
        switch (card.kind)
        {
            case CardKind.Troop:
                stats.Add(("Troops", card.troop.count.ToString()));
                stats.Add(("Health", $"{card.troop.hp * boost:0}"));
                stats.Add(("Damage", $"{card.troop.damage * boost:0}"));
                return null;
            case CardKind.Camp:
                stats.Add(("Health", $"{card.camp.troop.hp * boost:0}"));
                stats.Add(("Damage", $"{card.camp.troop.damage * boost:0}"));
                return $"A camp: a troop every {card.camp.interval:0.#}s";
            case CardKind.Roller:
                stats.Add(("Damage to each foe", $"{card.roller.damage * boost:0}"));
                return "Rolls from the base over the bridge";
            case CardKind.Tower:
                var tower = Array.Find(_config.towers, t => t != null && t.id == card.tower)?.stats;
                if (tower == null) return "A tower";
                float critEvery = card.CritEveryAt(level), reach = card.RangeAt(level);
                stats.Add(("Health", $"{tower.structure.hp * boost:0}"));
                stats.Add((tower.burst > 1 ? "Damage a volley" : "Damage",
                    $"{tower.damage * boost:0}" + (tower.burst > 1 ? $" x{tower.burst}" : "")));
                if (reach != 1f) stats.Add(("Range", $"+{reach - 1f:P0}"));
                if (critEvery > 0f) stats.Add(("Sure crit every", $"{critEvery:0.#}s, {card.critDamage:0.#}x"));
                return "A tower";
            case CardKind.Passive:
                float twice = card.Perk(level, PerkKind.DoubleYield);
                return Lines("Passive: never played",
                    card.fisher ? $"A dog fishes off your ship: a catch worth {_config.fishMeat} meat every " +
                                  $"{_config.fishInterval * (1f - card.Perk(level, PerkKind.Interval)):0.##}s" +
                                     (twice > 0f ? $", {twice:P0} chance of twice that" : "") : null,
                    card.startGold > 0 ? $"+{card.StartGoldAt(level)} gold at the start of a match" : null,
                    card.giantBone > 0f ? $"{card.GiantBoneAt(level):P0} of thrown bones fly giant, {card.GiantBoneDamageAt(level):0.##}x damage" : null,
                    card.treasureEvery > 0f ? $"A treasure chest falls on a bridge every {card.TreasureEveryAt(level):0.#}s, " +
                                              $"{card.treasureGoldMin + card.TreasureGoldAt(level)}-{card.treasureGoldMax + card.TreasureGoldAt(level)} gold" : null,
                    card.poison > 0f ? $"Arrows poison troops for {card.poisonSeconds:0.#}s, {card.PoisonAt(level):0.##%} of full health a second" : null,
                    card.GarrisonAt(level) > 0 ? $"{card.GarrisonAt(level)} troops come out of the base when it falls below " +
                                                 string.Join(" and ", Array.ConvertAll(card.garrisonAt, a => a.ToString("P0"))) + " health" : null,
                    card.BaseHealthAt(level) > 0f ? $"Your base +{card.BaseHealthAt(level):P0} health" : null);
            case CardKind.Artillery:
            {
                int color = _cards.Color(card.id);
                int shrapnel = Mathf.RoundToInt(card.ColorPerk(color, PerkKind.Shrapnel));
                float smoke = card.ColorPerk(color, PerkKind.Smoke);
                stats.Add(("Damage", $"{card.artillery.damage * boost:0}"));
                if (shrapnel > 0) stats.Add(("Shrapnel", $"{shrapnel} x {card.artillery.shrapnelDamage * boost:0}"));
                if (smoke > 0f) stats.Add(("Smoke", $"{smoke:0.#}s, {card.artillery.smokeDps * boost:0}/s"));
                return "A shell from the sky on any spot, flyers too";
            }
            case CardKind.Guard:
                return "Passive: never played. In your deck it mans a post of your base (up to 2)";
            default:
                return null;
        }
    }

    static string Lines(params string[] lines) => string.Join("\n", Array.FindAll(lines, l => !string.IsNullOrEmpty(l)));
}
