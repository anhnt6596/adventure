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
        _deck.clicked += () => { if (_card != null) _cards.ToggleDeck(_card.id); };
        _upgrade.clicked += () =>
        {
            if (_card == null) return;
            if (_cards.Owns(_card.id)) _cards.Upgrade(_card);
            else _cards.Unlock(_card);
        };
        root.Q<Button>("close-button").clicked += Close;
    }

    public void Bind(CardDef card, CardCollection cards, CardBattleConfig config)
    {
        if (_cards != null) _cards.Changed -= Refresh;
        _card = card;
        _cards = cards;
        _config = config;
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

    // What the card does, in numbers at its level now.
    string Describe()
    {
        var card = _card;
        int level = Mathf.Max(1, _cards.Level(card.id));
        float boost = card.StatsAt(level);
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
            case CardKind.Guard:
                return "Mans a post of your base, picked in the Base Guards slots";
            default:
                return "";
        }
    }
}
