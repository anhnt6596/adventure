using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// All about one item (Docs/design/UI_DESIGN.md, Bag): how many are held, what it gives, the levels that drop it and what it is made of. A tap
// on a part goes on to that part here, the way to it always standing at the top as a chain of small pictures; a tap on one of those goes
// back to it. It fills the item popup, the bag's and a card's alike.
public sealed class ItemAbout : VisualElement
{
    const int Places = 2;   // the levels shown that drop it

    readonly Action _short, _made;
    readonly Action<int, string> _goTo;
    readonly List<string> _way = new List<string>();   // from the one asked for to the one shown
    CardCollection _cards;
    CardBattleConfig _config;

    // shortOf: Dog Coin wanting for a craft. goTo: to a level on the map, for an item; null where there is no going to one.
    // made: the one asked for has been crafted.
    public ItemAbout(Action shortOf, Action<int, string> goTo, Action made = null)
    {
        _short = shortOf;
        _goTo = goTo;
        _made = made;
        styleSheets.Add(Kit.Style("StageMap"));   // the chapters' stamps
        styleSheets.Add(Kit.Style("ItemAbout"));
        AddToClassList("item-about");
        // A level skipped in the popup over this one gives more of it.
        RegisterCallback<AttachToPanelEvent>(_ => { if (_cards != null) _cards.Changed += Draw; });
        RegisterCallback<DetachFromPanelEvent>(_ => { if (_cards != null) _cards.Changed -= Draw; });
    }

    // The one shown already keeps its way.
    public void Show(CardCollection cards, CardBattleConfig config, string id)
    {
        _cards = cards;
        _config = config;
        if (_way.Count == 0 || _way[0] != id)
        {
            _way.Clear();
            _way.Add(id);
        }
        Draw();
    }

    void Draw()
    {
        Clear();
        if (_cards.Item(_way[_way.Count - 1]) is not ItemDef item) return;
        Way();

        var top = Box(this, "item-about__top");
        top.Add(RewardSlot.Named(item));
        var words = Box(top, "item-about__words");
        Line(words, "item-about__name", CardFace.ItemName(item.id, item.displayName));
        Line(words, "body-text", L.Text("bag.held", _cards.Items(item.id)));
        foreach (var (key, text) in Gains(item.gain))
        {
            var row = Box(words, "item-about__gain-row");
            Box(row, "item-about__gain-icon").AddToClassList(CardFace.StatIcon(key));
            Line(row, "body-text", text).AddToClassList("item-about__gain");
        }

        bool made = item.recipe != null && item.recipe.Length > 0;
        var levels = _config.LevelsDropping(item.id);
        var open = levels.Where(_cards.LevelOpen).ToList();
        if (open.Count > 0)
        {
            Line(this, "item-about__label", L.Text("cards.dropHere"));
            foreach (int level in Enumerable.Reverse(open).Take(made ? 1 : Places)) Place(level, item.id);
        }
        else if (levels.Count > 0) Line(this, "body-text", L.Text("cards.dropLater", _config.LevelCode(levels[0])));
        else if (!made) Line(this, "body-text", L.Text("cards.noDrop"));
        if (made) Recipe(item);
    }

    // What it adds, a line for each number, with the key of the number's name.
    public static IEnumerable<(string key, string text)> Gains(GearGain gain)
    {
        if (gain.health > 0f) yield return ("cards.health", $"{L.Text("cards.health")} +{gain.health * 100f:0.##}%");
        if (gain.damage > 0f) yield return ("cards.power", $"{L.Text("cards.power")} +{gain.damage * 100f:0.##}%");
        if (gain.armor > 0f) yield return ("cards.armor", $"{L.Text("cards.armor")} +{gain.armor:0.##}");
        if (gain.attackSpeed > 0f) yield return ("cards.attackSpeed", $"{L.Text("cards.attackSpeed")} +{gain.attackSpeed * 100f:0.##}%");
        if (gain.mana > 0f) yield return ("cards.mana", $"{L.Text("cards.mana")} +{gain.mana * 100f:0.##}%");
    }

    void Way()
    {
        var row = Box(this, "item-about__way");
        for (int i = 0; i < _way.Count; i++)
        {
            if (_cards.Item(_way[i]) is not ItemDef item) continue;
            if (i > 0) Line(row, "item-about__then", "›");
            int step = i;
            var slot = RewardSlot.Named(item);
            slot.EnableInClassList("item-about__here", i == _way.Count - 1);
            Kit.Tap(slot, () =>
            {
                _way.RemoveRange(step + 1, _way.Count - step - 1);
                Draw();
            });
            row.Add(slot);
        }
    }

    void Place(int level, string item)
    {
        var place = Box(this, "item-about__place");
        Box(place, "item-about__stamp").Add(new ChapterStamp(_config.chapters[_config.ChapterOf(level)]));
        Line(place, "item-about__code", _config.LevelCode(level));
        if (_goTo != null) place.Add(Kit.Button(L.Text("cards.goStage"), Kit.Role.Blue, Kit.Size.Medium, () => _goTo(level, item)));
    }

    void Recipe(ItemDef item)
    {
        Line(this, "item-about__label", L.Text("cards.recipe"));
        var row = Box(this, "item-about__parts");
        foreach (var part in item.recipe)
        {
            if (_cards.Item(part.item) is not ItemDef of) continue;
            var slot = RewardSlot.Named(of, $"{_cards.Items(part.item)}/{part.count}");
            slot.EnableInClassList("item-about__part--short", _cards.Items(part.item) < part.count);
            Kit.Tap(slot, () =>
            {
                _way.Add(part.item);
                Draw();
            });
            row.Add(slot);
        }
        row.Add(CraftButton(item));
    }

    // Shut until the parts are there. A part made leads back to what it is for.
    Button CraftButton(ItemDef item)
    {
        bool can = item.recipe.All(p => _cards.Items(p.item) >= p.count);
        var craft = Kit.Button("", can ? Kit.Role.Green : Kit.Role.Grey, Kit.Size.Large, () =>
        {
            if (!_cards.CanCraft(item.id))
            {
                _short();
                return;
            }
            bool asked = _way.Count == 1;
            if (!asked) _way.RemoveAt(_way.Count - 1);
            _cards.Craft(item.id);
            if (asked) _made?.Invoke();
            Draw();
        });
        Kit.Price(craft, L.Text("cards.craft"), "icon--coin", item.recipeCoins, _cards.DogCoins < item.recipeCoins);
        craft.SetEnabled(can);
        return craft;
    }

    static VisualElement Box(VisualElement parent, string cls)
    {
        var box = new VisualElement();
        box.AddToClassList(cls);
        parent.Add(box);
        return box;
    }

    static Label Line(VisualElement parent, string cls, string text)
    {
        var line = new Label(text) { pickingMode = PickingMode.Ignore };
        line.AddToClassList(cls);
        parent.Add(line);
        return line;
    }
}
