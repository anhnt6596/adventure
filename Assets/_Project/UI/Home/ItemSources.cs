using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine.UIElements;

// Over the page or window it is asked from: where an item is found. The furthest levels open that drop it stand as circles; a
// tap on one raises a small "Battle" over it, which leads to getting ready for that level. An item made of others shows
// them too, each leading to where it is found, with CRAFT.
sealed class ItemSources : VisualElement
{
    const int Shown = 2;

    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly Action _short;
    readonly Action<int> _fight;
    VisualElement _raised;   // the "Battle" up now

    // shortOf: Dog Coin wanting for the craft. fight: to a level, null where there is no going to one.
    public ItemSources(CardCollection cards, CardBattleConfig config, string id, Action shortOf, Action<int> fight)
    {
        _cards = cards;
        _config = config;
        _short = shortOf;
        _fight = fight;
        name = "item-sources";
        styleSheets.Add(Kit.Style("ItemSources"));
        AddToClassList("gear-overlay");
        RegisterCallback<ClickEvent>(evt =>
        {
            evt.StopPropagation();
            if (evt.target == this) RemoveFromHierarchy();
            else Raise(null);
        });

        var panel = new VisualElement();
        panel.AddToClassList("gear-sources");
        Add(panel);
        var item = cards.Item(id);
        Text(panel, NameOf(id)).AddToClassList("gear-sources__name");
        if (CardFace.HasItemArt(item))
        {
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("gear-sources__icon");
            CardFace.ApplyItemArt(icon, item);
            panel.Add(icon);
        }
        bool made = item?.recipe != null && item.recipe.Length > 0;
        Levels(panel, id, made);
        if (made) Recipe(panel, item);
        panel.Add(Kit.Button(L.Text("cards.close"), Kit.Role.Blue, Kit.Size.Medium, RemoveFromHierarchy));
    }

    string NameOf(string id) => CardFace.ItemName(id, _cards.Item(id)?.displayName ?? id);

    static Label Text(VisualElement parent, string text)
    {
        var label = new Label(text);
        parent.Add(label);
        return label;
    }

    void Levels(VisualElement panel, string id, bool made)
    {
        var all = Enumerable.Range(0, _config.levels.Length)
            .Where(i => _config.levels[i]?.itemDrops is string[] drops && Array.IndexOf(drops, id) >= 0).ToList();
        var open = all.Where(_cards.LevelOpen).ToList();
        if (open.Count == 0)
        {
            if (all.Count > 0) Text(panel, L.Text("cards.dropLater", all[0] + 1)).AddToClassList("body-text");
            else if (!made) Text(panel, L.Text("cards.noDrop")).AddToClassList("body-text");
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
        var circle = new Button { text = (level + 1).ToString() };
        circle.RemoveFromClassList(Button.ussClassName);
        circle.AddToClassList("gear-stage__circle");
        place.Add(circle);
        if (_fight == null)
        {
            circle.pickingMode = PickingMode.Ignore;
            return place;
        }
        var bubble = new Button(() => _fight(level)) { text = L.Text("lobby.battle") };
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

    void Recipe(VisualElement panel, ItemDef item)
    {
        Text(panel, L.Text("cards.recipe")).AddToClassList("body-text");
        var parts = new ScrollView();
        Kit.Swipe(parts);
        panel.Add(parts);
        foreach (var part in item.recipe)
        {
            var line = Text(parts, $"{NameOf(part.item)}   {_cards.Items(part.item)}/{part.count}");
            line.AddToClassList("body-text");
            line.RegisterCallback<ClickEvent>(_ => parent.Add(new ItemSources(_cards, _config, part.item, _short, _fight)));
        }
        bool can = item.recipe.All(p => _cards.Items(p.item) >= p.count);
        var craft = Kit.Button("", can ? Kit.Role.Green : Kit.Role.Grey, Kit.Size.Large, () =>
        {
            RemoveFromHierarchy();
            if (_cards.CanCraft(item.id)) _cards.Craft(item.id);
            else _short();
        });
        Kit.Price(craft, L.Text("cards.craft"), "icon--coin", item.recipeCoins, _cards.DogCoins < item.recipeCoins);
        craft.SetEnabled(can);
        panel.Add(craft);
    }
}
