using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class QuestsPage : GoalsPage { public QuestsPage(VisualElement root) : base(root, false) { } }
public sealed class AchievementsPage : GoalsPage { public AchievementsPage(VisualElement root) : base(root, true) { } }

// The daily quests and the achievements: the same page with other rows.
public abstract class GoalsPage : FullPage
{
    readonly bool _achievements;
    readonly VisualElement _icon;
    ScrollView _list;
    VisualElement _tabs;
    Label _summary, _status;
    GoalGroup? _filter;

    protected GoalsPage(VisualElement root, bool achievements) : base(root)
    {
        _achievements = achievements;
        _icon = Icon(achievements ? "menu-trophy" : "menu-quest", 82);
        _icon.styleSheets.Add(Kit.Style("GoalsPopup"));
        Page.styleSheets.Add(Kit.Style("GoalsPopup"));
    }

    public void Bind(CardCollection cards, CardBattleConfig config)
    {
        bool filtered = _filter.HasValue;
        _filter = null;
        Open(cards, config, filtered);
        _list.scrollOffset = Vector2.zero;
        Kit.OpenPage(Page);
    }

    protected override string Title => L.Text(_achievements ? "goals.records" : "goals.daily");
    protected override VisualElement TitleIcon => _icon;

    protected override void Make()
    {
        if (_achievements) _tabs = Box(Page, "gp-tabs");
        else
        {
            var summary = Box(Page, "gp-summary");
            _summary = Caption(summary, "");
            Box(summary, "gp-line");
            _status = Caption(summary, "");
        }
        _list = new ScrollView(ScrollViewMode.Vertical);
        _list.AddToClassList("gp-list");
        Kit.Swipe(_list);
        Page.Add(_list);
        Page.Add(Kit.CornerBack(Close));
    }

    static Label Caption(VisualElement parent, string text, string cls = "gp-label")
    {
        var label = new Label(text) { pickingMode = PickingMode.Ignore };
        label.AddToClassList(cls);
        parent.Add(label);
        return label;
    }

    static VisualElement Icon(string id, int size)
    {
        var image = new VisualElement { pickingMode = PickingMode.Ignore };
        image.AddToClassList(id == "coin" || id == "gem" ? "icon--" + id : "gp-" + id);
        image.style.width = image.style.height = size;
        return image;
    }

    protected override void Tick()
    {
        if (!_achievements) Countdown();
    }

    void Countdown() => _status.text = Kit.ResetsIn();

    protected override void Draw()
    {
        _list.Clear();
        if (_achievements)
        {
            var tracks = Config.achievements.Where(a => a != null && Cards.NextMilestone(a) != null)
                .OrderByDescending(Cards.AchievementReady).ToArray();
            _tabs.Clear();
            Tab(null, false);
            foreach (GoalGroup group in Enum.GetValues(typeof(GoalGroup)))
                Tab(group, tracks.Any(a => a.group == group && Cards.AchievementReady(a)));
            foreach (var a in tracks.Where(a => !_filter.HasValue || _filter == a.group))
            {
                var m = Cards.NextMilestone(a).Value;
                var row = Row(_list, a.icon, Goal(a.displayName, m.target), Math.Min(Cards.Lifetime(a.stat), m.target),
                    m.target, m.prizes, false, Cards.MilestonesClaimed(a), () => Cards.ClaimAchievement(a));
                row.name = a.id;
            }
            return;
        }
        var quests = Cards.Quests
            .OrderBy(q => Cards.QuestClaimed(q) ? 2 : Cards.QuestReady(q) ? 0 : 1).ToArray();
        _summary.text = L.Text("goals.completed", quests.Count(q => Cards.QuestProgress(q) >= q.target), quests.Length);
        Countdown();
        VisualElement pair = null;
        for (int i = 0; i < quests.Length; i++)
        {
            var q = quests[i];
            if (i % 2 == 0) pair = Box(_list, "gp-pair");
            Row(pair, q.icon, Goal(q.displayName, q.target), Cards.QuestProgress(q), q.target, Cards.QuestPrizes(q),
                Cards.QuestClaimed(q), 0, () => Cards.ClaimQuest(q));
        }
    }

    // For the lesson that leads here (GiftCardTutorial).
    internal VisualElement ClaimButtonOf(AchievementDef a) => _list?.Q(a.id)?.Q(className: "gp-claim");
    internal void Reveal(VisualElement e)
    {
        if (e != null && _list != null && _list.contentContainer.Contains(e)) _list.ScrollTo(e);
    }

    static string Goal(string key, long target) => key.StartsWith("goals.")
        ? L.Text(key, target.ToString("N0")) : key.Replace("{n}", target.ToString("N0"));

    void Tab(GoalGroup? group, bool ready)
    {
        var tab = new Button(() => { _filter = group; _list.scrollOffset = Vector2.zero; Draw(); });
        tab.Add(new Label(L.Text("goals.tab." + (group?.ToString() ?? "All"))) { pickingMode = PickingMode.Ignore });
        tab.RemoveFromClassList(Button.ussClassName);
        tab.AddToClassList("gp-tab");
        tab.EnableInClassList("gp-active", _filter == group);
        if (ready) Kit.Notice(tab);
        _tabs.Add(tab);
    }

    VisualElement Row(VisualElement parent, string icon, string title, long progress, long target, Prize[] prizes,
        bool claimed, int tier, Func<List<(Prize prize, string card)>> claim)
    {
        bool ready = progress >= target && !claimed;
        var row = Box(parent, "gp-row");
        row.AddToClassList(_achievements ? "gp-track" : "gp-daily");
        row.EnableInClassList("gp-ready", ready);
        row.EnableInClassList("gp-claimed", claimed);
        var top = _achievements ? row : Box(row, "gp-top");
        var emblem = Box(top, _achievements ? "gp-medal" : "gp-emblem");
        emblem.Add(Icon(icon, _achievements ? 96 : 112));
        if (tier > 0) Caption(emblem, tier.ToString(), "gp-tier");
        var objective = Box(top, "gp-objective");
        Caption(objective, title, "gp-title");
        var meter = Box(objective, "gp-meter");
        Box(meter, "gp-fill").style.width = Length.Percent(100f * progress / Math.Max(1, target));
        Caption(meter, $"{progress:N0} / {target:N0}", "gp-count");
        var bottom = _achievements ? row : Box(row, "gp-bottom");
        var loot = Box(bottom, "gp-loot");
        var icons = new List<VisualElement>();
        if (!claimed) foreach (var p in prizes) icons.Add(PrizeView(loot, p));
        var action = Box(bottom, "gp-action");
        if (ready)
        {
            var button = Kit.Button(L.Text("goals.claim"), Kit.Role.Green, Kit.Size.Medium, () => Claim(icons, claim));
            button.AddToClassList("gp-claim");
            action.Add(button);
        }
        if (claimed)
        {
            action.AddToClassList("gp-received");
            Box(action, "gp-tick");
            Caption(action, L.Text("goals.claimed"), "gp-check");
        }
        return row;
    }

    VisualElement PrizeView(VisualElement parent, Prize prize)
    {
        var icon = PrizeIcon.Of(prize, Config);
        icon.style.width = icon.style.height = 64;
        parent.Add(icon);
        Caption(parent, prize.amount.ToString("N0"));
        return icon;
    }

    // What was won flies from the row to where it is kept. The row is drawn again as it is claimed, so its places are read first.
    void Claim(List<VisualElement> icons, Func<List<(Prize prize, string card)>> claim)
    {
        var places = icons.Select(icon => icon.worldBound.center).ToArray();
        int at = 0;
        foreach (var (prize, card) in claim())
        {
            PrizeFlight.Go(Page, Config, prize, card, places[Mathf.Min(at, places.Length - 1)], Header.StoreOf(prize.kind), at);
            at++;
        }
    }
}
