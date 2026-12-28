using System;
using System.Collections.Generic;
using System.Linq;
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
public class CardPopup : BasePopup, IUnderHeader
{
    const long BubbleMs = 2000;

    protected override EffectType AppearFx => EffectType.None;   // it opens as every full page: Kit.OpenPage
    protected override EffectType DisappearFx => EffectType.None;
    protected override bool CloseWhenClickBackground => false;

    readonly VisualElement _page, _rank, _stars, _levelRow, _stats, _levelActions, _bubble, _slots, _gearActions;
    readonly VisualElement _levelPage, _gearPage;
    readonly Button _levelTab, _gearTab;
    readonly Button _previous, _next;
    readonly ScrollView _levelScroll;
    List<CardDef> _sequence;
    int _index;
    RepeatClickManipulator _levelHold;
    readonly Label _grade, _level, _info, _effect, _gearNote;
    readonly VisualElement _gearNotice;
    readonly Button _visit;   // to the card at work on the island
    readonly Image _picture, _face;
    readonly ModelView _model;
    PageHeader _header;   // the one shared (Pages)
    IVisualElementScheduledItem _bubbleHide;
    bool _gearShown;

    CardDef _card;
    CardCollection _cards;
    CardBattleConfig _config;

    public CardPopup(VisualElement root) : base(root)
    {
        _page = root.Q<VisualElement>("popup");
        _grade = root.Q<Label>("grade");
        _picture = root.Q<Image>("picture");
        _model = new ModelView();
        _model.AddToClassList("detail__turning");
        _picture.parent.Add(_model);
        _rank = root.Q<VisualElement>("rank");
        _stars = root.Q<VisualElement>("stars");
        _levelRow = root.Q<VisualElement>("level-row");
        _level = root.Q<Label>("level");
        _face = root.Q<Image>("face");
        _face.scaleMode = ScaleMode.ScaleAndCrop;
        _info = root.Q<Label>("info");
        _effect = root.Q<Label>("effect");
        _stats = root.Q<VisualElement>("stats");
        _visit = root.Q<Button>("visit");
        Kit.Dress(_visit, Kit.Role.Blue, Kit.Size.Medium);
        _visit.clicked += () =>
        {
            var card = _card;
            Close();
            HomeView.Current?.Visit(card);
        };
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
        _gearNotice = Kit.Notice(_gearTab);

        _levelScroll = root.Q<ScrollView>("level-scroll");
        Kit.Swipe(_levelScroll);

        _page.Add(Kit.CornerBack(Close));
        _previous = AddArrow(-1);
        _next = AddArrow(1);
        _page.Add(_arrow = new GuideArrow(TipTarget));
    }

    Button AddArrow(int direction)
    {
        var button = Kit.FlatButton("", () => Step(direction));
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
        _tip = TipKind.None;
        _bubbleHide?.Pause();
        _bubble.RemoveFromClassList("detail__bubble--shown");
        _levelScroll.scrollOffset = Vector2.zero;
        Refresh();
    }

    // tip: what the player was sent here to do, its tab open and an arrow over its button until it is done. fight, shop: the way from
    // here to a level on the map, for an item or card, and to the chest shop; at home it knows them itself.
    public void Bind(CardDef card, CardCollection cards, CardBattleConfig config, List<CardDef> sequence,
                     TipKind tip = TipKind.None, Action<int, string> fight = null, Action shop = null)
    {
        (_fight, _shop) = (fight, shop);
        _levelHold?.Cancel();
        if (_cards != null) _cards.Changed -= Refresh;
        _card = card;
        _sequence = sequence;
        _index = sequence.FindIndex(entry => entry.id == card.id);
        _levelScroll.scrollOffset = Vector2.zero;
        _cards = cards;
        _config = config;
        _tip = tip;
        _before = Standing();
        _gearShown = GearTip;
        _bubble.RemoveFromClassList("detail__bubble--shown");
        _cards.Changed += Refresh;
        Refresh();
        Kit.OpenPage(_page);
    }

    public bool HasHeader => true;

    public void Take(PageHeader header)
    {
        _header = header;
        header.Fill("");
        _page.Add(header);
        _page.Query<GuideArrow>().ForEach(arrow => arrow.BringToFront());
        if (_cards != null && _card != null) ShowTitle();
    }

    TipKind _tip;
    Action<int, string> _fight;
    Action _shop;
    readonly GuideArrow _arrow;
    string _before;   // how the card stood when the tip was given

    bool GearTip => _tip is TipKind.Equip or TipKind.Promote or TipKind.Craft;

    string Standing()
    {
        int filled = 0, slots = _cards.NextColor(_card)?.items?.Length ?? 0;
        for (int i = 0; i < slots; i++) if (_cards.Slotted(_card.id, i)) filled++;
        return $"{_cards.Owns(_card.id)}|{_cards.Level(_card.id)}|{_cards.Rank(_card.id)}|{_cards.Color(_card.id)}|{filled}";
    }

    // The button to tap for the tip, or the tab it is under.
    VisualElement TipTarget()
    {
        if (_tip == TipKind.None || _card == null || _page.Q("card-reveal") != null) return null;
        if (_page.Q("item-sources") is VisualElement open)
            return _tip == TipKind.Craft ? open.Q<Button>(className: "btn--green") : null;
        return TargetOf(_tip);
    }

    // For the lesson that leads here, too (OutfitCardTutorial).
    internal CardDef Card => _card;
    internal bool OnGear => _gearShown;
    internal VisualElement TargetOf(TipKind tip)
    {
        switch (tip)
        {
            case TipKind.Unlock:
            case TipKind.RankUp: return _rank.Q<Button>(className: "detail__rank-button");
            case TipKind.LevelUp: return _gearShown ? _levelTab : _levelActions.Q<Button>(className: "btn--green");
            case TipKind.Equip: return _gearShown ? _slots.Q(className: "gear-slot--ready") : _gearTab;
            case TipKind.Craft: return _gearShown ? _slots.Q(className: "gear-slot--craft") : _gearTab;
            case TipKind.Promote: return _gearShown ? _gearActions.Q<Button>() : _gearTab;
            default: return null;
        }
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
        _model.Clear3D();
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

        _levelTab.text = L.Text(_card.HasLevels ? "cards.level" : "cards.about");
        _gearTab.text = L.Text("cards.gear");
        _levelRow.Q<Label>(className: "detail__level-key").text = _levelTab.text;
        ShowTitle();
        ShowModel(owned);

        ShowRank(owned);
        ShowLevel(owned);
        ShowGear(owned);
        _gearNotice.style.display = owned && _cards.CanPromote(_card) ? DisplayStyle.Flex : DisplayStyle.None;
        // A tab only for what the card has.
        _gearTab.style.display = _card.HasGear ? DisplayStyle.Flex : DisplayStyle.None;
        _levelTab.parent.style.display = _card.HasLevels || _card.HasGear ? DisplayStyle.Flex : DisplayStyle.None;
        ShowTab(_gearShown && _card.HasGear);

        // Made, the item is for putting on.
        if (_tip == TipKind.Craft && _slots.Q(className: "gear-slot--ready") != null) _tip = TipKind.Equip;
        else if (_tip != TipKind.None && Standing() != _before) _tip = TipKind.None;
    }

    // The card's model, turned by dragging, showing off at a tap; its picture for a card without one.
    void ShowModel(bool owned)
    {
        bool turns = _model.Show(_card, owned);
        _model.style.display = turns ? DisplayStyle.Flex : DisplayStyle.None;
        bool art = !turns && CardPortrait.HasIllustration(_card);
        _picture.parent.EnableInClassList("detail__model--art", art);
        var portrait = turns ? null : CardPortrait.For(_card);
        _picture.image = portrait;
        _picture.scaleMode = art ? ScaleMode.ScaleAndCrop : ScaleMode.ScaleToFit;
        _picture.tintColor = owned ? Color.white : Color.gray;
        _picture.style.display = portrait != null ? DisplayStyle.Flex : DisplayStyle.None;
    }

    // The name, then a tag for a card never played, passive or at home.
    void ShowTitle()
    {
        _header.Title = CardFace.NameOf(_card).ToUpperInvariant();
        _header.Show(_cards);
        _header.TitleExtra.Clear();
        if (_card.kind == CardKind.Passive || _card.Group == CardGroup.HomeFront)
        {
            var tag = new Label(L.Text(_card.kind == CardKind.Passive ? "cards.passive" : "cards.home"));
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
                button = Kit.Button(L.Text("cards.unlock"), Kit.Role.Green, Kit.Size.Action, () =>
                {
                    if (_cards.CanUnlock(_card)) CardFace.Unlock(_page, _card, _cards);
                    else OpenCoins();
                });
                if (_config.unlockCoins > 0)
                    Kit.Price(button, L.Text("cards.unlock"), "icon--coin", _config.unlockCoins, !_cards.CanUnlock(_card));
            }
        }
        else if (_cards.NextRankShards(_card, out int need))
        {
            bar = CardFace.ShardBar(have, need);
            if (_cards.CanRankUp(_card)) button = Kit.Button(L.Text("cards.rankUp"), Kit.Role.Green, Kit.Size.Action, () =>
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
        if (!owned || _cards.NextRankShards(_card, out _))
        {
            var card = _card;
            var more = Kit.FlatButton("+", () => _uiSystem.ShowIn(_page, new ItemSources(_cards, _config, card, Fight(), Shop())));
            more.AddToClassList("detail__more");
            progress.Add(more);
        }
        _rank.Add(progress);
        var place = Add(_rank, "detail__rank-place");
        if (button == null) return;
        button.AddToClassList("detail__rank-button");
        Kit.Invite(button);
        place.Add(button);
    }

    void ShowLevel(bool owned)
    {
        _levelRow.style.display = owned && _card.HasLevels ? DisplayStyle.Flex : DisplayStyle.None;
        _level.text = _cards.Level(_card.id).ToString();
        var stats = new List<(string name, string value)>();
        string effect = Effect(_card, stats);
        _effect.text = Kit.Lines(effect);
        _effect.style.display = string.IsNullOrEmpty(effect) ? DisplayStyle.None : DisplayStyle.Flex;
        _visit.text = L.Text("cards.visit");
        _visit.style.display = owned && _card.Group == CardGroup.HomeFront && HomeView.Current != null ? DisplayStyle.Flex : DisplayStyle.None;
        _face.image = CardPortrait.For(_card);
        _face.tintColor = owned ? Color.white : Color.gray;
        _info.text = Kit.Lines(CardFace.StoryOf(_card));
        _stats.Clear();
        if (_card.kind == CardKind.Admiral) AddSkill(L.Text("cards.commanderSkill"), CommanderSkill(_card));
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
        if (_card.kind == CardKind.Troop) AddPassives(owned);
        foreach (var perk in _card.starPerks) AddStarPerk(perk, owned);
        if (_card.kind == CardKind.Admiral)
            for (int step = 1; step <= _card.colors.Length; step++) AddTeamPerk(step, owned);

        if (_levelHold?.IsPressing == true && owned && _cards.CanUpgrade(_card)
            && _cards.NextCost(_card, out int price))
        {
            _levelActions.Q<Label>(className: "btn__amount").text = price.ToString();
            return;
        }
        _levelHold?.Cancel();
        _levelHold = null;
        _levelActions.Clear();
        bool admiral = owned && _card.kind == CardKind.Admiral;
        _levelActions.EnableInClassList("detail__actions--two", admiral && _card.HasLevels);
        if (admiral) _levelActions.Add(ChooseButton());
        if (owned && _card.HasLevels) _levelActions.Add(LevelButton());
    }

    // What one star brings, fainter until it is reached. A discount says how much it comes to by then, all told.
    // What the whole team has of an admiral once he is at a color.
    void AddTeamPerk(int step, bool owned)
    {
        var team = new TeamGain();
        team.Add(_card, step);
        string gain = team.health > 0f ? L.Text("cards.teamHealth", $"{team.health * 100f:0.#}%")
            : team.damage > 0f ? L.Text("cards.teamDamage", $"{team.damage * 100f:0.#}%")
            : team.mana > 0f ? L.Text("cards.teamMana", $"{team.mana:0.#}") : null;
        if (gain == null) return;
        var row = Add(_stats, "detail__stat");
        row.EnableInClassList("detail__stat--later", !owned || _cards.Color(_card.id) < step);
        var name = new Label(gain);
        name.AddToClassList("detail__stat-name");
        name.AddToClassList("body-text");
        row.Add(name);
        var at = new Label(CardFace.GradeName(_card, step));
        at.AddToClassList("detail__stat-value");
        row.Add(at);
    }

    void AddStarPerk(StarPerk perk, bool owned)
    {
        var row = Add(_stats, "detail__stat");
        row.EnableInClassList("detail__stat--later", !owned || _cards.Rank(_card.id) < perk.star);
        var name = new Label(perk.kind == PerkKind.ChestDiscount
            ? L.Text("cards.chestDiscount", $"{_card.PerkOfStars(perk.star, perk.kind) * 100f:0}%")
            : L.Text("cards.chestBuys", perk.value));
        name.AddToClassList("detail__stat-name");
        name.AddToClassList("body-text");
        row.Add(name);
        var stars = new StarRow(32f, perk.star);
        stars.Show(perk.star);
        row.Add(stars);
    }

    // An admiral is taken into battle from here; the one who goes already says so.
    Button ChooseButton()
    {
        bool chosen = _cards.Admiral == _card.id;
        var b = Kit.Button(L.Text(chosen ? "cards.chosen" : "cards.choose"), chosen ? Kit.Role.Grey : Kit.Role.Blue, Kit.Size.Action, () => _cards.SetAdmiral(_card.id));
        b.AddToClassList("detail__choose");
        b.SetEnabled(!chosen);
        return b;
    }

    // LEVEL UP with its Dog Coin price. At the player's level it is grey; short of Dog Coin the price turns red. The
    // tap then only explains why.
    Button LevelButton()
    {
        if (!_cards.LevelCost(_card, out int coins))
        {
            var max = Kit.Button(L.Text("cards.maxLevel"), Kit.Role.Grey, Kit.Size.Action);
            max.SetEnabled(false);
            return max;
        }
        bool capped = !_cards.NextCost(_card, out _);
        if (!capped && _cards.CanUpgrade(_card))
        {
            var upgrade = Kit.Button("", Kit.Role.Green, Kit.Size.Action);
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
        Button b = null;
        b = Kit.Button("", capped ? Kit.Role.Grey : Kit.Role.Green, Kit.Size.Action, () =>
        {
            if (capped) ShowBubble(b, "cards.cap");
            else if (_cards.CanUpgrade(_card)) _cards.Upgrade(_card);
            else OpenCoins();
        });
        Kit.Price(b, L.Text("cards.levelUp"), "icon--coin", coins, !capped && _cards.DogCoins < coins);
        return b;
    }

    void OpenCoins() => _uiSystem.ShowIn(Root, new CoinPopup(_cards, _config, _uiSystem));

    const float BubbleGap = 24f;   // its tail's room above the button

    void ShowBubble(Button over, string key)
    {
        _bubble.Q<Label>(className: "detail__bubble-text").text = L.Text(key);
        Vector2 at = _page.WorldToLocal(new Vector2(over.worldBound.center.x, over.worldBound.yMin));
        _bubble.style.left = at.x;
        _bubble.style.bottom = _page.layout.height - at.y + BubbleGap;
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
        string note = step == null ? L.Text("cards.maxGear")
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
                bool makes = !held && PowerTip.Craftable(_cards, _card, slot);
                view.EnableInClassList("gear-slot--craft", makes);
                var veil = Add(view, "gear-slot__veil");
                var mark = Add(veil, "gear-mark");
                Add(mark, held ? "gear-plus" : "detail__chevron");
                if (held) Add(mark, "gear-plus-bar");
                var action = new Label(held ? L.Text("cards.equip") : makes ? L.Text("cards.craft").ToUpperInvariant() : L.Text("cards.find")) { pickingMode = PickingMode.Ignore };
                action.AddToClassList("gear-slot__action");
                veil.Add(action);
                Kit.Tap(view, () => { if (held) _cards.Slot(_card, slot); else ShowSources(id); });
            }
            else if (itemDef != null)   // worn, or of a card not owned yet: what it is and what it adds
                Kit.Tap(view, () => RewardSlot.Say(_page, view,
                    string.Join("\n", ItemAbout.Gains(itemDef.gain).Prepend(CardFace.ItemName(id, itemDef.displayName)))));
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
        var promote = Kit.Button(L.Text("cards.promote"), Kit.Role.Green, Kit.Size.Action, () =>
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
        _uiSystem.ShowIn(_page, new ItemSources(_cards, _config, id, OpenCoins, Fight()));
        _arrow.BringToFront();   // it goes on to a button in there
    }

    // From here to a level on the map, and to the chest shop; null where there is no going there.
    Action<int, string> Fight()
    {
        var go = HomeView.Current != null ? HomeView.Current.OpenMap : _fight;
        return go == null ? null : (level, id) =>
        {
            _page.Q("item-sources")?.RemoveFromHierarchy();
            go(level, id);
        };
    }

    Action Shop()
    {
        var go = HomeView.Current != null ? HomeView.Current.OpenShop : _shop;
        return go == null ? null : () =>
        {
            _page.Q("item-sources")?.RemoveFromHierarchy();
            go();
        };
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

    // What an admiral does as the commander, in a few words: his skills are named, their numbers left out.
    static string CommanderSkill(CardDef admiral) => admiral.skill switch
    {
        CardKind.Hounds => L.Text("skill.hounds", admiral.troop.count, admiral.troop.life),
        CardKind.IceRain => L.Text("skill.iceRain"),
        CardKind.DragonPalm => L.Text("skill.dragonPalm"),
        _ => "",
    };

    // A troop's passives, each in a few words under the color it opens at, fainter until the card is there. None opens before
    // the color skills do (TroopStats.Opened).
    void AddPassives(bool owned)
    {
        var troop = _card.troop;
        int now = owned ? _card.Grade(_cards.Color(_card.id)) : -1;
        void Passive(bool has, int grade, string text)
        {
            if (!has) return;
            grade = Mathf.Max(grade, _config.skillGrade);
            AddSkill(L.Text("cards.passiveAt", L.Text("cards.grade" + grade)), text, later: now < grade);
        }
        string when = L.Text("passive.when." + troop.hour);
        Passive(troop.passiveArmor > 0f, 0, L.Text("passive.armor", troop.passiveArmor.ToString("0.#")));
        Passive(troop.critChance > 0f, 0, L.Text("passive.crit", troop.critChance.ToString("P0"), troop.critDamage.ToString("0.#")));
        Passive(troop.hourSpeed > 0f, troop.hourGrade, L.Text("passive.hourSpeed", when, troop.hourSpeed.ToString("P0")));
        Passive(troop.hourDamage > 0f, troop.hourGrade, L.Text("passive.hourDamage", when, troop.hourDamage.ToString("P0")));
        Passive(troop.frenzy > 0f, troop.frenzyGrade, L.Text("passive.frenzy", troop.frenzy.ToString("P0")));
        Passive(troop.cruelty > 0f, troop.crueltyGrade, L.Text("passive.cruelty", troop.cruelty.ToString("P0")));
        Passive(troop.revive > 0f, troop.reviveGrade, L.Text("passive.revive", troop.revive.ToString("P0")));
        Passive(troop.shellGuard > 0f, troop.shellGuardGrade, L.Text("passive.shellGuard", troop.shellGuard.ToString("0.#")));
        Passive(troop.poison > 0f, troop.poisonGrade, L.Text("passive.poison", troop.poisonSeconds.ToString("0.#"), troop.poison.ToString("P0")));
        Passive(troop.wideBlast > 0f, troop.wideBlastGrade, L.Text("passive.wideBlast", troop.wideBlast.ToString("P0")));
    }

    // later: what the card has not reached yet, drawn fainter.
    void AddSkill(string title, string text, bool later = false)
    {
        var row = new VisualElement();
        row.AddToClassList("detail__skill");
        row.EnableInClassList("detail__skill--later", later);
        var head = new Label(title);
        head.AddToClassList("detail__skill-title");
        row.Add(head);
        var line = new Label(Kit.Lines(text));
        line.AddToClassList("detail__skill-text");
        line.AddToClassList("body-text");
        row.Add(line);
        _stats.Add(row);
    }

    // The card's numbers at its level, stars and gear now, and what it does in a line or two; nothing more for a troop, whose
    // numbers say it.
    string Effect(CardDef card, List<(string name, string value)> stats)
    {
        int level = Mathf.Max(1, _cards.Level(card.id));
        float boost = card.StatsAt(level) * (1f + _cards.RankStats(card));
        var gear = _cards.Gear(card);
        switch (card.kind)
        {
            case CardKind.Troop:
                stats.Add((L.Text("cards.health"), $"{card.troop.hp * boost * (1f + gear.health):0}"));
                stats.Add((L.Text(card.troop.damageKind == DamageKind.Magic ? "cards.damageMagic" : "cards.damagePhysical"),
                    $"{card.troop.damage * boost * (1f + gear.damage):0}"));
                stats.Add((L.Text("cards.attackSpeed"), CardFace.Pace(card.troop.attackSpeed * (1f + gear.attackSpeed))));
                stats.Add((L.Text("cards.range"), CardFace.Reach(card.troop.range)));
                if (card.troop.armor + gear.armor > 0f) stats.Add((L.Text("cards.armor"), $"{card.troop.armor + gear.armor:0.#}"));
                if (card.troop.magicResist > 0f) stats.Add((L.Text("cards.magicResist"), $"{card.troop.magicResist:0.#}"));
                if (gear.mana > 0f) stats.Add((L.Text("cards.mana"), $"+{gear.mana * 100f:0.#}%"));
                return null;
            case CardKind.Shooter:
                stats.Add((L.Text("cards.health"), $"{card.shooter.structure.hp * boost:0}"));
                stats.Add((L.Text("cards.damage"), $"{card.shooter.damage * boost:0}"));
                stats.Add((L.Text("cards.attackSpeed"), CardFace.Pace(1f / card.shooter.charge)));
                stats.Add((L.Text("cards.range"), CardFace.Reach(card.shooter.range)));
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
            case CardKind.Fishing:
                float twice = card.Perk(level, PerkKind.DoubleYield);
                stats.Add((L.Text("cards.catchEvery"), L.Text("cards.minutes", (_cards.CatchEvery(card) / 60f).ToString("0.#"))));
                stats.Add((L.Text("cards.bucket"), L.Text("cards.catches", _cards.BucketSize(card))));
                return Lines(L.Text("cards.fish"),
                    twice > 0f ? L.Text("cards.double", twice.ToString("P0")) : null);
            case CardKind.Wheel:
                stats.Add((L.Text("cards.freeSpins"), _cards.WheelFreeDaily.ToString()));
                stats.Add((L.Text("cards.topGems"), Enumerable.Range(0, _config.wheel.Length).Select(_cards.WheelPrize)
                    .Where(p => p.kind == PrizeKind.Gems).Select(p => p.amount).DefaultIfEmpty().Max().ToString()));
                return L.Text("cards.wheel");
            case CardKind.Passive:
                if (card.ArmorUpAt(level) > 0)
                    stats.Add((L.Text("cards.armor"), $"+{card.ArmorUpAt(level):0.##}"));
                return Lines(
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
            default:
                return null;
        }
    }

    static string Lines(params string[] lines) => string.Join("\n", Array.FindAll(lines, l => !string.IsNullOrEmpty(l)));
}
