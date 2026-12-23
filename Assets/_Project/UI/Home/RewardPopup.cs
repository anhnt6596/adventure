using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine.UIElements;

// What the player was just given, over the home screen: a title, a line under it, the rewards as tiles and one button.
public sealed class RewardPopup : VisualElement
{
    RewardPopup(string title, string caption, IEnumerable<RewardSlot> slots, IEnumerable<string> notes, Action closed)
    {
        this.StretchToParentSize();
        var body = new VisualElement();
        body.AddToClassList("reward-popup");
        Line(body, caption, "reward-popup__caption");
        var row = new VisualElement();
        row.AddToClassList("reward-popup__row");
        body.Add(row);
        float delay = .15f;
        foreach (var slot in slots)
        {
            row.Add(slot.Explained(this));
            Reveal.Land(slot, delay);
            delay += .08f;
        }
        foreach (var note in notes) Line(body, note, "reward-popup__note");
        var actions = new VisualElement();
        actions.AddToClassList("kit-popup__actions");
        actions.Add(Kit.Button(L.Text("prep.done"), Kit.Role.Green, Kit.Size.Large, () =>
        {
            RemoveFromHierarchy();
            closed?.Invoke();
        }));
        body.Add(actions);
        Add(Kit.Popup(title, body));
    }

    // The player level reached, and what each level gained since the last one shown gave, the deck slot it lets the
    // player open among it. Closing marks them shown.
    public static RewardPopup LevelUp(CardCollection cards, CardBattleConfig config)
    {
        var slots = new List<RewardSlot>();
        var notes = new List<string>();
        for (int level = cards.LevelShown + 1; level <= cards.PlayerLevel; level++)
        {
            foreach (var reward in config.playerLevelRewards)
                if (reward.level == level && reward.prizes != null)
                    slots.AddRange(reward.prizes.Select(prize => RewardSlot.Of(prize, config)));
            if (!cards.ActionsOnly)
                notes.AddRange(config.deckSlots.Where(s => s.level == level).Select(s => L.Text("reward.slot", s.coins)));
        }
        return new RewardPopup(L.Text("reward.levelUp"), L.Text("hud.level", cards.PlayerLevel), slots, notes, cards.MarkLevelShown);
    }

    // What skipping a three-star level gave: the win's Dog Coin, XP and items.
    public static RewardPopup Skipped(int level, int dogCoins, int xp, List<string> items, CardCollection cards)
    {
        var slots = new List<RewardSlot>();
        if (dogCoins > 0) slots.Add(RewardSlot.Coins(dogCoins));
        if (xp > 0) slots.Add(RewardSlot.Xp(xp));
        slots.AddRange(items.GroupBy(id => id).Select(g => (item: cards.Item(g.Key), n: g.Count())).Where(g => g.item != null)
            .Select(g => RewardSlot.Of(g.item, g.n)));
        return new RewardPopup(L.Text("prep.loot"), L.Text("reward.skipped", level + 1), slots, Enumerable.Empty<string>(), null);
    }

    static void Line(VisualElement parent, string text, string cls)
    {
        var line = new Label(text);
        line.AddToClassList(cls);
        parent.Add(line);
    }
}
