using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class GoalsPopup : VisualElement
{
    readonly CardCollection _cards;
    readonly CardBattleConfig _config;
    readonly bool _achievements;
    readonly PageHeader _header;
    readonly ScrollView _list;
    readonly VisualElement _tabs, _toast;
    readonly Label _summary, _status;
    GoalGroup? _filter;
    DateTime _day;
    IVisualElementScheduledItem _hide;

    // The host can route the header menu to its navigation drawer.
    public event Action MenuRequested;

    public GoalsPopup(CardCollection cards, CardBattleConfig config, bool achievements)
    {
        _cards = cards;
        _config = config;
        _achievements = achievements;
        styleSheets.Add(Resources.Load<StyleSheet>("GoalsPopup"));
        AddToClassList("kit");
        AddToClassList("goals-page");
        _header = new PageHeader(L.Text(achievements ? "goals.records" : "goals.daily"),
            () => Add(new EnergyPopup(cards)));
        Add(_header);
        _header.Q(className: "page-header__title-row").Insert(0,
            Icon(achievements ? "menu-trophy" : "menu-quest", 82));
        _header.Q<Button>(className: "menu-button").clicked += () =>
        {
            if (MenuRequested != null) MenuRequested();
            else RemoveFromHierarchy();
        };
        _header.Show(cards);
        var summary = Box(this, "gp-summary");
        _summary = Caption(summary, "");
        Box(summary, "gp-line");
        _status = Caption(summary, "");
        if (achievements) _tabs = Box(this, "gp-tabs");
        _list = new ScrollView(ScrollViewMode.Vertical);
        _list.AddToClassList("gp-list");
        Add(_list);
        var back = Kit.CornerBack(RemoveFromHierarchy);
        back.Add(Icon("back", 92));
        Add(back);
        _toast = Box(this, "gp-toast");
        _toast.pickingMode = PickingMode.Ignore;
        _toast.style.display = DisplayStyle.None;
        RegisterCallback<AttachToPanelEvent>(_ => { _cards.Changed += Build; Build(); });
        RegisterCallback<DetachFromPanelEvent>(_ => _cards.Changed -= Build);
        RegisterCallback<KeyDownEvent>(e =>
        {
            if (e.keyCode == KeyCode.Escape) { e.StopPropagation(); RemoveFromHierarchy(); }
        });
        focusable = true;
        schedule.Execute(Focus);
        schedule.Execute(Tick).Every(1000);
    }

    static VisualElement Box(VisualElement parent, string cls)
    {
        var box = new VisualElement();
        box.AddToClassList(cls);
        parent.Add(box);
        return box;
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

    void Tick()
    {
        if (_day != DateTime.Today) Build();
        else if (!_achievements) Countdown();
    }

    void Countdown() => _status.text = L.Text("goals.reset",
        (_day.AddDays(1) - DateTime.Now).ToString(@"hh\:mm\:ss"));

    void Build()
    {
        _day = DateTime.Today;
        _header.Refresh();
        _list.Clear();
        if (_achievements)
        {
            var tracks = _config.achievements.Where(a => a != null && _cards.NextMilestone(a) != null)
                .OrderByDescending(_cards.AchievementReady).ToArray();
            int ready = tracks.Count(_cards.AchievementReady);
            _summary.text = L.Text("goals.lifetime");
            _status.text = ready > 0 ? L.Text("goals.ready", ready) : L.Text("goals.none");
            _tabs.Clear();
            Tab(null, false);
            foreach (GoalGroup group in Enum.GetValues(typeof(GoalGroup)))
                Tab(group, tracks.Any(a => a.group == group && _cards.AchievementReady(a)));
            foreach (var a in tracks.Where(a => !_filter.HasValue || _filter == a.group))
            {
                var m = _cards.NextMilestone(a).Value;
                Row(_list, a.icon, Title(a.displayName, m.target), Math.Min(_cards.Lifetime(a.stat), m.target),
                    m.target, m.prizes, false, _cards.MilestonesClaimed(a), () => Show(_cards.ClaimAchievement(a)));
            }
            return;
        }
        var quests = _config.quests.Where(q => q != null)
            .OrderBy(q => _cards.QuestClaimed(q) ? 2 : _cards.QuestReady(q) ? 0 : 1).ToArray();
        _summary.text = L.Text("goals.completed", quests.Count(q => _cards.QuestProgress(q) >= q.target), quests.Length);
        Countdown();
        VisualElement pair = null;
        for (int i = 0; i < quests.Length; i++)
        {
            var q = quests[i];
            if (i % 2 == 0) pair = Box(_list, "gp-pair");
            Row(pair, q.icon, Title(q.displayName, q.target), _cards.QuestProgress(q), q.target, q.prizes,
                _cards.QuestClaimed(q), 0, () => Show(_cards.ClaimQuest(q)));
        }
    }

    static string Title(string key, long target) => key.StartsWith("goals.")
        ? L.Text(key, target.ToString("N0")) : key.Replace("{n}", target.ToString("N0"));

    void Tab(GoalGroup? group, bool ready)
    {
        var tab = new Button(() => { _filter = group; _list.scrollOffset = Vector2.zero; Build(); })
            { text = L.Text("goals.tab." + (group?.ToString() ?? "All")) };
        tab.RemoveFromClassList(Button.ussClassName);
        tab.AddToClassList("gp-tab");
        tab.EnableInClassList("gp-active", _filter == group);
        if (ready) Box(tab, "gp-dot").pickingMode = PickingMode.Ignore;
        _tabs.Add(tab);
    }

    void Row(VisualElement parent, string icon, string title, long progress, long target, Prize[] prizes,
        bool claimed, int tier, Action claim)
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
        if (!claimed) foreach (var p in prizes) PrizeView(loot, p);
        var action = Box(bottom, "gp-action");
        if (ready)
        {
            var button = Kit.Button(L.Text("goals.claim"), Kit.Role.Green, Kit.Size.Medium, claim);
            button.AddToClassList("gp-claim");
            action.Add(button);
        }
        if (claimed)
        {
            action.AddToClassList("gp-received");
            Box(action, "gp-tick");
            Caption(action, L.Text("goals.claimed"), "gp-check");
        }
    }

    void PrizeView(VisualElement parent, Prize prize, string card = null)
    {
        if (prize.kind == PrizeKind.DogCoin || prize.kind == PrizeKind.Gems)
        {
            parent.Add(Icon(prize.kind == PrizeKind.Gems ? "gem" : "coin", parent == _toast ? 52 : 64));
            Caption(parent, prize.amount.ToString("N0"));
        }
        else Caption(parent, PrizeText.Full(prize, _config, card));
    }

    void Show(List<(Prize prize, string card)> given)
    {
        if (given.Count == 0) return;
        _toast.Clear();
        Caption(_toast, "+");
        foreach (var g in given) PrizeView(_toast, g.prize, g.card);
        _toast.style.display = DisplayStyle.Flex;
        _hide?.Pause();
        _hide = schedule.Execute(() => _toast.style.display = DisplayStyle.None).StartingIn(1300);
    }
}
