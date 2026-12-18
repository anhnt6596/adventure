using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// Daily quests or achievements, over the home screen: a row each with its progress, its prizes and Claim once done.
// Claimable rows come first, claimed quests and finished achievements last.
public sealed class GoalsPopup : VisualElement
{
    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly bool _achievements;
    readonly ScrollView _list;
    readonly Label _result;

    public GoalsPopup(CardCollection cards, CardBattleConfig config, bool achievements)
    {
        _cards = cards;
        _config = config;
        _achievements = achievements;
        AddToClassList("wheel-dimmer");

        var panel = new VisualElement();
        panel.AddToClassList("wheel-panel");
        panel.AddToClassList("goals-panel");
        Add(panel);

        var title = new Label(achievements ? "Achievements" : "Daily Quests");
        title.AddToClassList("wheel-title");
        panel.Add(title);

        _list = new ScrollView(ScrollViewMode.Vertical);
        _list.AddToClassList("goals-list");
        panel.Add(_list);

        _result = new Label(" ");
        _result.AddToClassList("wheel-result");
        panel.Add(_result);

        var close = new Button(RemoveFromHierarchy) { text = "Close" };
        close.AddToClassList("wheel-close");
        panel.Add(close);

        Build();
        RegisterCallback<AttachToPanelEvent>(_ => _cards.Changed += Build);
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Build);
    }

    void Build()
    {
        _list.Clear();
        if (_achievements)
        {
            foreach (var a in _config.achievements.Where(a => a != null)
                         .OrderBy(a => _cards.AchievementReady(a) ? 0 : _cards.NextMilestone(a) != null ? 1 : 2))
            {
                var next = _cards.NextMilestone(a);
                long target = next?.target ?? a.milestones.LastOrDefault().target;
                long done = System.Math.Min(_cards.Lifetime(a.stat), target);
                _list.Add(Row(Name(a.displayName, target), done, target, next?.prizes, _cards.AchievementReady(a),
                    next == null, () => Show(_cards.ClaimAchievement(a))));
            }
            return;
        }
        foreach (var q in _config.quests.Where(q => q != null)
                     .OrderBy(q => _cards.QuestReady(q) ? 0 : _cards.QuestClaimed(q) ? 2 : 1))
            _list.Add(Row(Name(q.displayName, q.target), _cards.QuestProgress(q), q.target, q.prizes,
                _cards.QuestReady(q), _cards.QuestClaimed(q), () => Show(_cards.ClaimQuest(q))));
    }

    VisualElement Row(string name, long done, long target, Prize[] prizes, bool ready, bool finished,
                      System.Action claim)
    {
        var row = new VisualElement();
        row.AddToClassList("goal");
        row.EnableInClassList("goal--ready", ready);
        row.EnableInClassList("goal--finished", finished);

        var text = new VisualElement();
        text.AddToClassList("goal__text");
        row.Add(text);
        var label = new Label(name);
        label.AddToClassList("goal__name");
        text.Add(label);
        var bar = new VisualElement();
        bar.AddToClassList("goal__bar");
        var fill = new VisualElement();
        fill.AddToClassList("goal__fill");
        fill.style.width = Length.Percent(target > 0 ? 100f * done / target : 100f);
        bar.Add(fill);
        var count = new Label($"{done}/{target}");
        count.AddToClassList("goal__count");
        bar.Add(count);
        text.Add(bar);

        var prize = new Label(prizes == null ? "" : string.Join("\n", prizes.Select(p => PrizeText.Full(p, _config))));
        prize.AddToClassList("goal__prize");
        row.Add(prize);

        var button = new Button(claim) { text = finished ? "Done" : "Claim" };
        button.AddToClassList("goal__claim");
        button.SetEnabled(ready);
        row.Add(button);
        return row;
    }

    static string Name(string displayName, long target) =>
        (displayName ?? "").Replace("{n}", target.ToString("N0"));

    void Show(List<(Prize prize, string card)> given)
    {
        if (given.Count == 0) return;
        _result.text = string.Join(", ", given.Select(g => PrizeText.Full(g.prize, _config, g.card))) + "!";
    }
}
