using System.Collections.Generic;
using UnityEngine.UIElements;

// What skipping a three-star level gave, over the home screen: the win's Dog Coin, XP and item, and whatever player
// level it reached handed over.
public sealed class SkipPopup : VisualElement
{
    public SkipPopup(int level, int dogCoins, int xp, List<(Prize prize, string card)> rewards, List<string> items,
                     CardCollection cards, CardBattleConfig config)
    {
        AddToClassList("wheel-dimmer");
        var panel = new VisualElement();
        panel.AddToClassList("wheel-panel");
        Add(panel);

        var title = new Label($"Level {level + 1} skipped");
        title.AddToClassList("wheel-title");
        panel.Add(title);
        Line(panel, $"+{dogCoins} Dog Coin");
        Line(panel, $"+{xp} XP");
        foreach (var (prize, card) in rewards) Line(panel, $"+ {PrizeText.Full(prize, config, card)}");
        foreach (var id in items) Line(panel, $"+1 {cards.Item(id)?.displayName ?? id}");

        var ok = new Button(RemoveFromHierarchy) { text = "OK" };
        ok.AddToClassList("wheel-button");
        ok.AddToClassList("wheel-button--free");
        panel.Add(ok);
    }

    static void Line(VisualElement parent, string text)
    {
        var l = new Label(text);
        l.AddToClassList("levelup-line");
        parent.Add(l);
    }
}
