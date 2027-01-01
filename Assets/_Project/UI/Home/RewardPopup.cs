using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine.UIElements;

// What the player was just given, over the home screen: a title, a line under it, the rewards as tiles and one button.
public sealed class RewardPopup : VisualElement
{
    RewardPopup(string title, string caption, IEnumerable<RewardSlot> slots, IUISystem ui)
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
            row.Add(slot.Explained(ui));
            Reveal.Land(slot, delay);
            delay += .08f;
        }
        var actions = new VisualElement();
        actions.AddToClassList("kit-popup__actions");
        actions.Add(Kit.Button(L.Text("prep.done"), Kit.Role.Green, Kit.Size.HalfAction, RemoveFromHierarchy));
        body.Add(actions);
        Add(Kit.Popup(title, body));
    }

    // What skipping a three-star level so many times gave, all together: the wins' Dog Coin, XP, card shards and items.
    public static RewardPopup Skipped(int level, int times, int dogCoins, int xp, List<string> items, List<Prize> shards,
                                      CardCollection cards, CardBattleConfig config, IUISystem ui)
    {
        var slots = new List<RewardSlot>();
        if (dogCoins > 0) slots.Add(RewardSlot.Coins(dogCoins));
        if (xp > 0) slots.Add(RewardSlot.Xp(xp));
        slots.AddRange(shards.Select(s => RewardSlot.Of(s, config, s.card, cards)));
        slots.AddRange(items.GroupBy(id => id).Select(g => (item: cards.Item(g.Key), n: g.Count())).Where(g => g.item != null)
            .Select(g => RewardSlot.Of(g.item, g.n)));
        return new RewardPopup(L.Text("prep.loot"), L.Text("reward.skipped", config.LevelCode(level), times), slots, ui);
    }

    // What was just given, as it was given: alike ones together, a random one as what it turned out.
    public static RewardPopup Given(string title, string caption, IEnumerable<Prize> prizes, CardCollection cards, CardBattleConfig config,
                                    IUISystem ui) =>
        new RewardPopup(title, caption, prizes.Select(p => RewardSlot.Of(p, config, p.kind == PrizeKind.Item ? p.item : p.card, cards)), ui);

    static void Line(VisualElement parent, string text, string cls)
    {
        var line = new Label(text);
        line.AddToClassList(cls);
        parent.Add(line);
    }
}
