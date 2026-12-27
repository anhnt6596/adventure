using System;
using System.Collections.Generic;
using System.Linq;
using Core.Save;

// Daily quests and achievements: what the player has done, counted today and over the whole game, which of today's
// quests have been claimed, and how many milestones of each achievement.
public partial class CardCollection
{
    readonly Dictionary<GoalStat, long> _today = new Dictionary<GoalStat, long>();
    readonly Dictionary<GoalStat, long> _lifetime = new Dictionary<GoalStat, long>();
    readonly HashSet<string> _questsClaimed = new HashSet<string>();
    readonly Dictionary<string, int> _milestones = new Dictionary<string, int>();
    int _goalsDay;
    int _lastCoins, _streak;
    readonly HashSet<string> _winningAdmirals = new();
    readonly HashSet<string> _collectedItems = new();

    void GoalsToday()
    {
        int day = Today;
        if (_goalsDay != day)
        {
            _goalsDay = day;
            _today.Clear();
            _questsClaimed.Clear();
        }
        if (TodayCount(GoalStat.LoginDays) == 0)
        {
            _today[GoalStat.LoginDays] = 1;
            _lifetime[GoalStat.LoginDays] = Lifetime(GoalStat.LoginDays) + 1;
        }
    }

    public bool AchievementsOpen => LevelsWon >= _config.goalsAfterLevels;
    public bool QuestsOpen => PlayerLevel >= _config.questsLevel;

    // Today's quests, less those the player has no way to do yet.
    public IEnumerable<QuestDef> Quests => _config.quests.Where(q => q != null && (q.stat != GoalStat.WheelSpins || WheelOpen));

    // All a quest gives now: its own prizes, and its XP, which grows with the player's level.
    public Prize[] QuestPrizes(QuestDef quest)
    {
        if (quest.xp <= 0) return quest.prizes;
        float grown = 1f + _config.questXpGrowth * Math.Max(0, PlayerLevel - _config.questsLevel);
        return quest.prizes.Append(new Prize { kind = PrizeKind.Xp, amount = (int)Math.Round(quest.xp * grown) }).ToArray();
    }

    // Something done, so many times: counted today and for good. Written with whatever the caller writes next.
    void Count(GoalStat stat, long times = 1)
    {
        if (times <= 0) return;
        GoalsToday();
        _today[stat] = TodayCount(stat) + times;
        _lifetime[stat] = Lifetime(stat) + times;
    }

    long TodayCount(GoalStat stat) => _today.TryGetValue(stat, out long n) ? n : 0;

    public long Lifetime(GoalStat stat) => stat switch
    {
        GoalStat.Levels => LevelsWon,
        GoalStat.PlayerLevel => PlayerLevel,
        GoalStat.CardsOwned => _owned.Values.Count(c => c.level > 0),
        GoalStat.AdmiralsOwned => OwnedOfKind(CardKind.Admiral),
        GoalStat.TroopsOwned => OwnedOfKind(CardKind.Troop, CardKind.Shooter),
        GoalStat.SpellsOwned => OwnedOfKind(CardKind.Wind, CardKind.Barrier, CardKind.Artillery, CardKind.Roller),
        GoalStat.CardsAtFive => _owned.Values.Count(c => c.level >= 5),
        GoalStat.CardsAtTen => _owned.Values.Count(c => c.level >= 10),
        GoalStat.WinningAdmirals => _winningAdmirals.Count,
        GoalStat.ItemTypes => _collectedItems.Count,
        _ => _lifetime.TryGetValue(stat, out long n) ? n : 0
    };

    int OwnedOfKind(params CardKind[] kinds) =>
        _config.deck.Count(c => c != null && Owns(c.id) && kinds.Contains(c.kind));

    // A match played through, won or lost: its enemies downed and cards played counted, and the battle.
    public void CountBattle(bool won, int kills, int cardsPlayed)
    {
        Count(GoalStat.Battles);
        string admiral = Admiral;
        if (!string.IsNullOrEmpty(admiral)) Count(GoalStat.AdmiralBattles);
        if (won)
        {
            Count(GoalStat.Wins);
            if (!string.IsNullOrEmpty(admiral)) _winningAdmirals.Add(admiral);
            _streak++;
            _lifetime[GoalStat.BestStreak] = Math.Max(_streak, Lifetime(GoalStat.BestStreak));
        }
        else _streak = 0;
        Count(GoalStat.Kills, kills);
        Count(GoalStat.CardsPlayed, cardsPlayed);
        Flush();
    }

    public long QuestProgress(QuestDef quest)
    {
        GoalsToday();
        long done = quest.stat == GoalStat.Levels ? Lifetime(quest.stat) : TodayCount(quest.stat);
        return Math.Min(done, quest.target);
    }

    public bool QuestClaimed(QuestDef quest)
    {
        GoalsToday();
        return _questsClaimed.Contains(quest.id);
    }

    public bool QuestReady(QuestDef quest) => !QuestClaimed(quest) && QuestProgress(quest) >= quest.target;

    // Its prizes given, each with the card a card prize gave.
    public List<(Prize prize, string card)> ClaimQuest(QuestDef quest)
    {
        var given = new List<(Prize, string)>();
        if (!QuestReady(quest)) return given;
        _questsClaimed.Add(quest.id);
        Count(GoalStat.DailyClaims);
        foreach (var p in QuestPrizes(quest)) given.Add((p, Give(p)));
        Flush();
        return given;
    }

    // Milestones claimed so far.
    public int MilestonesClaimed(AchievementDef a) => _milestones.TryGetValue(a.id, out int n) ? n : 0;

    // The milestone to reach next; null once every one has been claimed.
    public Milestone? NextMilestone(AchievementDef a)
    {
        int n = MilestonesClaimed(a);
        return n < a.milestones.Length ? a.milestones[n] : (Milestone?)null;
    }

    public bool AchievementReady(AchievementDef a) =>
        NextMilestone(a) is Milestone m && Lifetime(a.stat) >= m.target;

    public List<(Prize prize, string card)> ClaimAchievement(AchievementDef a)
    {
        var given = new List<(Prize, string)>();
        if (!AchievementReady(a)) return given;
        var m = NextMilestone(a).Value;
        _milestones[a.id] = MilestonesClaimed(a) + 1;
        foreach (var p in m.prizes) given.Add((p, Give(p)));
        Flush();
        return given;
    }

    public bool AnyQuestReady => QuestsOpen && Quests.Any(QuestReady);
    public bool AnyAchievementReady => AchievementsOpen && _config.achievements.Any(a => a != null && AchievementReady(a));

    public void DebugCount(GoalStat stat, long times)
    {
        Count(stat, times);
        Flush();
    }

    public void DebugNewGoalsDay()
    {
        _goalsDay = 0;
        GoalsToday();
        Flush();
    }

    public void DebugResetAchievements()
    {
        _lifetime.Clear();
        _milestones.Clear();
        _winningAdmirals.Clear();
        _collectedItems.Clear();
        _streak = 0;
        Flush();
    }

    // "stat:n" joined by ';' for the counts, "id:n" for the milestones; today's with its day and claimed ids.
    void SaveGoals(SaveBag bag)
    {
        GoalsToday();
        // Each currency transaction flushes. Spending must never subtract from total earnings.
        Count(GoalStat.CoinsEarned, DogCoins - _lastCoins);
        _lastCoins = DogCoins;
        _collectedItems.UnionWith(_items.Where(p => p.Value > 0).Select(p => p.Key));
        bag.Set("goalItems", string.Join(",", _collectedItems));
        bag.Set("goalAdmirals", string.Join(",", _winningAdmirals));
        bag.Set("goalStreak", _streak);
        bag.Set("goalsDay", _goalsDay);
        bag.Set("goalsToday", string.Join(";", _today.Select(s => $"{s.Key}:{s.Value}")));
        bag.Set("questsClaimed", string.Join(",", _questsClaimed));
        bag.Set("lifetime", string.Join(";", _lifetime.Select(s => $"{s.Key}:{s.Value}")));
        bag.Set("milestones", string.Join(";", _milestones.Select(m => $"{m.Key}:{m.Value}")));
    }

    void LoadGoals(SaveBag bag)
    {
        _goalsDay = bag.Get("goalsDay", 0);
        ReadCounts(bag.Get("goalsToday", ""), _today);
        ReadCounts(bag.Get("lifetime", ""), _lifetime);
        _lastCoins = bag.Get("coins", 0);
        _streak = bag.Get("goalStreak", 0);
        _winningAdmirals.Clear();
        _winningAdmirals.UnionWith(bag.Get("goalAdmirals", "").Split(',').Where(id => id.Length > 0));
        _collectedItems.Clear();
        _collectedItems.UnionWith(bag.Get("goalItems", "").Split(',').Where(id => id.Length > 0));
        _collectedItems.UnionWith(_items.Where(p => p.Value > 0).Select(p => p.Key));
        _questsClaimed.Clear();
        foreach (var id in bag.Get("questsClaimed", "").Split(','))
            if (!string.IsNullOrEmpty(id)) _questsClaimed.Add(id);
        GoalsToday();
        _milestones.Clear();
        foreach (var entry in bag.Get("milestones", "").Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 2 && int.TryParse(p[1], out int n)) _milestones[p[0]] = n;
        }
    }

    static void ReadCounts(string text, Dictionary<GoalStat, long> into)
    {
        into.Clear();
        foreach (var entry in text.Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 2 && Enum.TryParse(p[0], out GoalStat stat) && long.TryParse(p[1], out long n))
                into[stat] = n;
        }
    }
}
