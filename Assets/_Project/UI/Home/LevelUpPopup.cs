using UnityEngine.UIElements;

// The level-up popup, over the home screen: the player level reached, and what each level gained since the last
// one shown gave, the deck slot it lets the player open among it. OK marks them shown.
public sealed class LevelUpPopup : VisualElement
{
    public LevelUpPopup(CardCollection cards, CardBattleConfig config)
    {
        AddToClassList("wheel-dimmer");
        var panel = new VisualElement();
        panel.AddToClassList("wheel-panel");
        Add(panel);

        var title = new Label("Level Up!");
        title.AddToClassList("wheel-title");
        panel.Add(title);
        var level = new Label($"Player level {cards.PlayerLevel}");
        level.AddToClassList("levelup-level");
        panel.Add(level);

        for (int lv = cards.LevelShown + 1; lv <= cards.PlayerLevel; lv++)
        {
            foreach (var reward in config.playerLevelRewards)
            {
                if (reward.level != lv || reward.prizes == null) continue;
                foreach (var prize in reward.prizes) Line(panel, $"+ {PrizeText.Full(prize, config)}");
            }
            if (!cards.ActionsOnly)
                foreach (var slot in config.deckSlots)
                    if (slot.level == lv) Line(panel, $"A new deck slot can be opened ({slot.coins} Dog Coin)");
        }

        var ok = new Button(() =>
        {
            RemoveFromHierarchy();
            cards.MarkLevelShown();
        }) { text = "OK" };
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
