using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// One card up close: its face, what it does at its level now, and its two actions, into or out of the deck and the
// upgrade (shards and coins). Opened from HomeView by tapping a card; stays up while the player acts on it.
//
// UXML/USS live next to this file and MUST be named CardPopup.* (the registry matches by file name). Fed with Bind
// after Show.
public class CardPopup : BasePopup
{
    readonly VisualElement _face;
    readonly Label _name, _level, _text;
    readonly Button _deck, _upgrade;
    readonly VisualElement _gear;
    string _missing;    // the item of the last tapped slot that has none to put in, its finder shown under the slots
    bool _finding;      // its Find opened: the levels it drops in listed
    System.Action<int> _goToLevel;

    CardDef _card;
    CardCollection _cards;
    CardBattleConfig _config;

    public CardPopup(VisualElement root) : base(root)
    {
        _face = root.Q<VisualElement>("face");
        _name = root.Q<Label>("card-name");
        _level = root.Q<Label>("card-level");
        _text = root.Q<Label>("card-text");
        _deck = root.Q<Button>("deck-button");
        _upgrade = root.Q<Button>("upgrade-button");
        _gear = root.Q<VisualElement>("gear");
        _deck.clicked += () => { if (_card != null) _cards.ToggleDeck(_card.id); };
        _upgrade.clicked += () =>
        {
            if (_card == null) return;
            if (_cards.Owns(_card.id)) _cards.Upgrade(_card);
            else _cards.Unlock(_card);
        };
        root.Q<Button>("close-button").clicked += Close;
    }

    // goToLevel: takes the player to a level, from an item's finder; null leaves the levels' buttons off.
    public void Bind(CardDef card, CardCollection cards, CardBattleConfig config, System.Action<int> goToLevel = null)
    {
        _goToLevel = goToLevel;
        if (_cards != null) _cards.Changed -= Refresh;
        _card = card;
        _cards = cards;
        _config = config;
        _missing = null;
        _finding = false;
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
        _face.Clear();
        _face.Add(CardFace.Card(_card, _cards));
        _name.text = _card.displayName;
        _level.text = owned ? $"Level {_cards.Level(_card.id)}" : "Locked";
        _text.text = owned ? Describe()
            : $"Collect {_config.unlockShards} of its shards from chests, then unlock it for {_config.unlockCoins} Dog Coin.";

        BuildGear(owned);
        _deck.style.display = owned ? DisplayStyle.Flex : DisplayStyle.None;
        if (!owned)
        {
            _upgrade.text = $"Unlock   {_cards.Shards(_card.id)}/{_config.unlockShards} shards  ·  {_config.unlockCoins} Dog Coin";
            _upgrade.SetEnabled(_cards.CanUnlock(_card));
            return;
        }

        bool inDeck = _cards.InDeck(_card.id);
        bool full = !inDeck && _cards.Deck.Count >= _cards.DeckSize;
        _deck.text = inDeck ? "Remove from deck" : full ? "Deck is full" : "Add to deck";
        _deck.EnableInClassList("btn--blue", !inDeck);
        _deck.EnableInClassList("btn--red", inDeck);
        _deck.SetEnabled(!full);

        if (_cards.NextCost(_card, out int shards, out int coins))
        {
            _upgrade.text = $"Upgrade   {shards} shards  ·  {coins} Dog Coin";
            _upgrade.SetEnabled(_cards.CanUpgrade(_card));
        }
        else
        {
            _upgrade.text = "Max level";
            _upgrade.SetEnabled(false);
        }
    }

    // The card's color and the slots toward the next: each slot shows its item, and a tap slots it when one is held,
    // crafts it when it can be, and otherwise says where it drops and what crafting it takes. Hidden for a card with
    // no colors or not owned.
    void BuildGear(bool owned)
    {
        _gear.Clear();
        bool has = owned && _card.colors != null && _card.colors.Length > 0;
        _gear.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
        if (!has) return;

        int color = _cards.Color(_card.id);
        var step = _cards.NextColor(_card);
        var head = new Label(step != null
            ? $"Color: {CardCollection.ColorNames[color]}  →  {CardCollection.ColorNames[color + 1]}"
            : $"Color: {CardCollection.ColorNames[color]} (top)");
        head.AddToClassList("gear__title");
        head.AddToClassList($"gear__title--{CardCollection.ColorNames[color].ToLowerInvariant()}");
        _gear.Add(head);
        if (step == null) return;

        var row = new VisualElement();
        row.AddToClassList("gear__slots");
        _gear.Add(row);
        for (int s = 0; s < step.items.Length; s++)
        {
            int slot = s;
            string id = step.items[s];
            var item = _cards.Item(id);
            bool slotted = _cards.Slotted(_card.id, s);
            int held = _cards.Items(id);
            var button = new Button(() => TapSlot(slot, id))
            {
                text = $"{item?.displayName ?? id}\n" + (slotted ? "slotted" : held > 0 ? $"have {held}" : _cards.CanCraft(id) ? "craft" : "missing")
            };
            button.AddToClassList("gear__slot");
            var icon = CardPortrait.ItemIcon(id);
            if (icon != null)
            {
                var image = new VisualElement { pickingMode = PickingMode.Ignore };
                image.AddToClassList("gear__icon");
                image.style.backgroundImage = new StyleBackground(icon);
                button.Insert(0, image);
            }
            button.EnableInClassList("gear__slot--in", slotted);
            button.EnableInClassList("gear__slot--ready", !slotted && (held > 0 || _cards.CanCraft(id)));
            row.Add(button);
        }

        var actions = new VisualElement();
        actions.AddToClassList("gear__actions");
        _gear.Add(actions);
        var all = new Button(() => _cards.SlotAll(_card)) { text = "Slot all" };
        all.AddToClassList("btn");
        all.AddToClassList("btn--blue");
        actions.Add(all);
        var up = new Button(() => _cards.Promote(_card)) { text = $"Up to {CardCollection.ColorNames[color + 1]}" };
        up.AddToClassList("btn");
        up.AddToClassList("btn--green");
        up.SetEnabled(_cards.CanPromote(_card));
        actions.Add(up);

        if (!string.IsNullOrEmpty(_missing)) BuildFinder(_missing);
    }

    void TapSlot(int slot, string id)
    {
        _missing = null;
        _finding = false;
        if (_cards.Slotted(_card.id, slot)) return;
        if (_cards.CanSlot(_card, slot)) { _cards.Slot(_card, slot); return; }
        if (_cards.CanCraft(id)) { _cards.Craft(id); return; }
        _missing = id;
        Refresh();
    }

    // Under the slots, for an item missing: its name, what crafting it takes, and Find, which lists the levels it
    // drops in with the chance, each a button to that level when it is open.
    void BuildFinder(string id)
    {
        var item = _cards.Item(id);
        var head = new VisualElement();
        head.AddToClassList("gear__finder");
        _gear.Add(head);
        var name = new Label($"{item?.displayName ?? id}  (have {_cards.Items(id)})");
        name.AddToClassList("gear__note");
        head.Add(name);
        var find = new Button(() => { _finding = !_finding; Refresh(); }) { text = _finding ? "Hide" : "Find" };
        find.AddToClassList("btn");
        find.AddToClassList("btn--blue");
        find.AddToClassList("gear__find");
        head.Add(find);

        if (item?.recipe != null && item.recipe.Length > 0)
        {
            var parts = System.Array.ConvertAll(item.recipe, p => $"{p.count} {_cards.Item(p.item)?.displayName ?? p.item} ({_cards.Items(p.item)})");
            var recipe = new Label($"Craft: {string.Join(" + ", parts)}" + (item.recipeCoins > 0 ? $" + {item.recipeCoins} Dog Coin" : ""));
            recipe.AddToClassList("gear__note");
            _gear.Add(recipe);
        }
        if (!_finding) return;

        int found = 0;
        for (int i = 0; i < _config.levels.Length; i++)
        {
            if (_config.levels[i].itemDrops == null) continue;
            foreach (var drop in _config.levels[i].itemDrops)
            {
                if (drop.item != id) continue;
                int level = i;
                bool open = _cards.LevelOpen(level);
                var go = new Button(() =>
                {
                    Close();
                    _goToLevel?.Invoke(level);
                }) { text = $"Level {level + 1}   {drop.chance:P0}" + (open ? "" : "   (locked)") };
                go.AddToClassList("gear__level");
                go.SetEnabled(open && _goToLevel != null);
                _gear.Add(go);
                found++;
            }
        }
        if (found == 0)
        {
            var none = new Label("No level drops it: craft it.");
            none.AddToClassList("gear__note");
            _gear.Add(none);
        }
    }

    // What the card does, in numbers at its level and gear now.
    string Describe()
    {
        var card = _card;
        int level = Mathf.Max(1, _cards.Level(card.id));
        float boost = card.StatsAt(level) * (1f + _cards.GearStats(card));
        switch (card.kind)
        {
            case CardKind.Troop:
                return $"{card.troop.count} troop(s)\n{card.troop.hp * boost:0} health\n{card.troop.damage * boost:0} damage";
            case CardKind.Camp:
                return $"A camp: a troop every {card.camp.interval:0.#}s\n{card.camp.troop.hp * boost:0} health\n{card.camp.troop.damage * boost:0} damage";
            case CardKind.Roller:
                return $"Rolls from the base over the bridge\n{card.roller.damage * boost:0} damage to each foe";
            case CardKind.Tower:
                var tower = System.Array.Find(_config.towers, t => t != null && t.id == card.tower)?.stats;
                if (tower == null) return "A tower";
                float critEvery = card.CritEveryAt(level), reach = card.RangeAt(level);
                return $"A tower\n{tower.structure.hp * boost:0} health\n{tower.damage * boost:0} damage" +
                       (tower.burst > 1 ? $" x{tower.burst} a volley" : "") +
                       (reach != 1f ? $"\n+{reach - 1f:P0} range" : "") +
                       (critEvery > 0f ? $"\nEvery {critEvery:0.#}s a sure crit, {card.critDamage:0.#}x damage" : "");
            case CardKind.Passive:
                float twice = card.Perk(level, PerkKind.DoubleYield);
                return "Passive: never played" +
                       (card.startMine ? $"\nA gold mine stands by your base from the start: {_config.mineGold} gold every " +
                                         $"{_config.mineGoldInterval * (1f - card.Perk(level, PerkKind.Interval)):0.##}s" +
                                         (twice > 0f ? $", {twice:P0} chance of twice that" : "") : "") +
                       (card.startGold > 0 ? $"\n+{card.StartGoldAt(level)} gold at the start of a match" : "") +
                       (card.giantBone > 0f ? $"\n{card.GiantBoneAt(level):P0} of thrown bones fly giant, {card.GiantBoneDamageAt(level):0.##}x damage" : "") +
                       (card.treasureEvery > 0f ? $"\nA treasure chest falls on a bridge every {card.TreasureEveryAt(level):0.#}s, " +
                                                  $"{card.treasureGoldMin + card.TreasureGoldAt(level)}-{card.treasureGoldMax + card.TreasureGoldAt(level)} gold" : "") +
                       (card.poison > 0f ? $"\nArrows poison troops for {card.poisonSeconds:0.#}s, {card.PoisonAt(level):0.##%} of full health a second" : "") +
                       (card.GarrisonAt(level) > 0 ? $"\n{card.GarrisonAt(level)} troops come out of the base when it falls below " +
                                                     string.Join(" and ", System.Array.ConvertAll(card.garrisonAt, a => a.ToString("P0"))) + " health" : "") +
                       (card.BaseHealthAt(level) > 0f ? $"\nYour base +{card.BaseHealthAt(level):P0} health" : "");
            case CardKind.Artillery:
            {
                int color = _cards.Color(card.id);
                int shrapnel = Mathf.RoundToInt(card.ColorPerk(color, PerkKind.Shrapnel));
                float smoke = card.ColorPerk(color, PerkKind.Smoke);
                return $"A shell from the sky on any spot\n{card.artillery.damage * boost:0} damage, flyers too" +
                       (shrapnel > 0 ? $"\n{shrapnel} pieces of shrapnel, {card.artillery.shrapnelDamage * boost:0} damage each" : "") +
                       (smoke > 0f ? $"\nSmoke for {smoke:0.#}s, {card.artillery.smokeDps * boost:0} damage a second" : "");
            }
            case CardKind.Guard:
                return "Passive: never played. In your deck it mans a post of your base (up to 2)";
            default:
                return "";
        }
    }
}
