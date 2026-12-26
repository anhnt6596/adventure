using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine.UIElements;

// Over the page or window it is asked from: an item, and where it is had (ItemAbout), or where a card's shards are found. For shards, the
// furthest levels open that drop them stand as circles; a tap on one raises a small "Battle" over it, which leads to that level on the map.
sealed class ItemSources : VisualElement
{
    const int Shown = 2;

    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly Action<int, string> _fight;
    readonly string _id;
    VisualElement _overlay;
    VisualElement _raised;   // the "Battle" up now

    // shortOf: Dog Coin wanting for the craft. fight: to a level, for this item; null where there is no going to one.
    public ItemSources(CardCollection cards, CardBattleConfig config, string id, Action shortOf, Action<int, string> fight)
        : this(cards, config, id, fight)
    {
        Action<int, string> leave = null;
        if (fight != null) leave = (level, item) => { RemoveFromHierarchy(); fight(level, item); };
        var about = new ItemAbout(() => { RemoveFromHierarchy(); shortOf(); }, leave, RemoveFromHierarchy);
        about.Show(cards, config, id);
        Panel(L.Text("cards.equipment"), null).Add(about);
    }

    // A card's shards: the levels that may give one at every win, and those not won yet with some for the first. With none
    // of them open, the chest shop, for a card that is in chests. shop: to it, null where there is no going there.
    public ItemSources(CardCollection cards, CardBattleConfig config, CardDef card, Action<int, string> fight, Action shop)
        : this(cards, config, card.id, fight)
    {
        var panel = Panel(CardFace.NameOf(card), icon => icon.style.backgroundImage = CardPortrait.For(card));
        var all = Enumerable.Range(0, config.levels.Length).Where(i => config.ChapterOf(i) >= 0 && config.levels[i] is LevelDef level
            && (level.shardDrops != null && level.shardDrops.Any(d => d.card == card.id)
                || !cards.Won(i) && level.firstWinPrizes != null
                    && level.firstWinPrizes.Any(p => p.kind == PrizeKind.Card && p.card == card.id))).ToList();
        Levels(panel, all, card.inChests ? null : "cards.noShard");
        if (card.inChests && !all.Any(cards.LevelOpen)) Shop(panel, card, shop);
    }

    ItemSources(CardCollection cards, CardBattleConfig config, string id, Action<int, string> fight)
    {
        _id = id;
        _cards = cards;
        _config = config;
        _fight = fight;
        name = "item-sources";
        styleSheets.Add(Kit.Style("ItemSources"));
        AddToClassList("item-sources");
        RegisterCallback<ClickEvent>(evt =>
        {
            evt.StopPropagation();
            if (evt.target == _overlay) RemoveFromHierarchy();
            else Raise(null);
        });
    }

    VisualElement Panel(string title, Action<VisualElement> picture)
    {
        var panel = new VisualElement();
        panel.AddToClassList("item-sources__body");
        Add(_overlay = Kit.Popup(title, panel, RemoveFromHierarchy));
        if (picture == null) return panel;
        var icon = new VisualElement { pickingMode = PickingMode.Ignore };
        icon.AddToClassList("item-sources__icon");
        picture(icon);
        panel.Add(icon);
        return panel;
    }

    void Shop(VisualElement panel, CardDef card, Action shop)
    {
        Text(panel, card.RollableAt(_cards.PlayerLevel) ? L.Text("cards.fromChests") : L.Text("cards.chestsLater", card.chestLevel))
            .AddToClassList("body-text");
        var chest = _config.chests.FirstOrDefault(c => c != null && c.inShop && c.itemTier == 0);
        if (chest == null) return;
        var picture = new ChestPicture(chest);
        picture.AddToClassList("item-sources__chest");
        panel.Add(picture);
        if (shop != null) panel.Add(Kit.Button(L.Text("cards.toShop"), Kit.Role.Green, Kit.Size.Large, shop));
    }

    static Label Text(VisualElement parent, string text)
    {
        var label = new Label(text);
        parent.Add(label);
        return label;
    }

    // none: what to say when no level gives it, null for nothing.
    void Levels(VisualElement panel, List<int> all, string none)
    {
        var open = all.Where(_cards.LevelOpen).ToList();
        if (open.Count == 0)
        {
            if (all.Count > 0) Text(panel, L.Text("cards.dropLater", _config.LevelCode(all[0]))).AddToClassList("body-text");
            else if (none != null) Text(panel, L.Text(none)).AddToClassList("body-text");
            return;
        }
        Text(panel, L.Text("cards.dropHere")).AddToClassList("body-text");
        var row = new VisualElement();
        row.AddToClassList("gear-stages");
        panel.Add(row);
        foreach (int level in open.Skip(open.Count - Shown)) row.Add(Stage(level));
    }

    VisualElement Stage(int level)
    {
        var place = new VisualElement();
        place.AddToClassList("gear-stage");
        var circle = new Button { text = _config.LevelCode(level) };
        circle.RemoveFromClassList(Button.ussClassName);
        circle.AddToClassList("gear-stage__circle");
        place.Add(circle);
        if (_fight == null)
        {
            circle.pickingMode = PickingMode.Ignore;
            return place;
        }
        var bubble = new Button(() => _fight(level, _id)) { text = L.Text("cards.goStage") };
        bubble.RemoveFromClassList(Button.ussClassName);
        bubble.AddToClassList("gear-stage__battle");
        var tail = new VisualElement { pickingMode = PickingMode.Ignore };
        tail.AddToClassList("gear-stage__tail");
        bubble.Add(tail);
        bubble.style.display = DisplayStyle.None;
        place.Add(bubble);
        circle.RegisterCallback<ClickEvent>(evt =>
        {
            evt.StopPropagation();
            Raise(_raised == bubble ? null : bubble);
        });
        return place;
    }

    void Raise(VisualElement bubble)
    {
        if (_raised != null) _raised.style.display = DisplayStyle.None;
        _raised = bubble;
        if (bubble != null) bubble.style.display = DisplayStyle.Flex;
    }
}
