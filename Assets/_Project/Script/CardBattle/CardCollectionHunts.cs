using System.Collections.Generic;
using Core.Save;
using UnityEngine;

// The hunts (Docs/design/GAME.md, Truy Quét): how far each ring has been cleared, and its runs today. Each ring has its own free runs a day and
// its own runs for ads, the count starting over each local day.
public partial class CardCollection
{
    sealed class Hunted
    {
        public int Best;      // rounds cleared in one run, at most
        public int Day;       // the day the counts below are of
        public int Played;    // runs begun that day
        public int Ads;       // ads watched that day for a run
    }

    readonly Dictionary<string, Hunted> _hunts = new Dictionary<string, Hunted>();

    Hunted Of(HuntDef hunt)
    {
        if (!_hunts.TryGetValue(hunt.chapter, out var hunted)) _hunts[hunt.chapter] = hunted = new Hunted();
        if (hunted.Day != Today) (hunted.Day, hunted.Played, hunted.Ads) = (Today, 0, 0);
        return hunted;
    }

    // Some ring open has a free run left today: the lobby's label says so.
    public bool AnyHuntFree => System.Array.Exists(_config.hunts, h => h != null && HuntOpen(h) && HuntFreeLeft(h) > 0);

    public bool HuntOpen(HuntDef hunt) => hunt.Chapter(_config) >= 0 && ChapterDone(hunt.Chapter(_config));
    public int HuntBest(HuntDef hunt) => Mathf.Min(Of(hunt).Best, hunt.rounds.Length);
    public bool HuntCleared(HuntDef hunt) => hunt.rounds.Length > 0 && HuntBest(hunt) >= hunt.rounds.Length;

    // Runs that may be begun now: today's free ones and those an ad has bought, less those begun.
    public int HuntTurnsLeft(HuntDef hunt) => Mathf.Max(0, _config.huntTurnsPerDay + Of(hunt).Ads - Of(hunt).Played);
    // Of those, the free ones not yet taken.
    public int HuntFreeLeft(HuntDef hunt) => Mathf.Max(0, _config.huntTurnsPerDay - Of(hunt).Played);
    public int HuntAdsLeft(HuntDef hunt) => HuntOpen(hunt) ? Mathf.Max(0, _config.huntAdTurnsPerDay - Of(hunt).Ads) : 0;

    // An ad watched to the end, with no run left: it buys one.
    public bool ClaimHuntAd(HuntDef hunt)
    {
        if (HuntTurnsLeft(hunt) > 0 || HuntAdsLeft(hunt) <= 0) return false;
        Of(hunt).Ads++;
        Count(GoalStat.AdsWatched);
        Flush();
        return true;
    }

    // A run begun: one of today's goes, whatever comes of it.
    public bool SpendHuntTurn(HuntDef hunt)
    {
        if (!HuntOpen(hunt) || HuntTurnsLeft(hunt) <= 0) return false;
        Of(hunt).Played++;
        Flush();
        return true;
    }

    // A run over with so many rounds cleared: each cleared for the first time gives its prizes, each cleared before one shard or item of the
    // chapter's. What it gave, alike ones together, the random ones as what they turned out.
    public List<Prize> EndHunt(HuntDef hunt, int cleared)
    {
        var given = new List<Prize>();
        var hunted = Of(hunt);
        var again = hunt.Again(_config);
        cleared = Mathf.Clamp(cleared, 0, hunt.rounds.Length);
        for (int r = 0; r < cleared; r++)
        {
            if (r >= hunted.Best)
                foreach (var prize in hunt.rounds[r].prizes) Prize.Gather(given, prize.Settled(Give(prize)));
            else if (again.Count > 0)
            {
                var prize = again[Random.Range(0, again.Count)];
                Prize.Gather(given, prize.Settled(Give(prize)));
            }
        }
        hunted.Best = Mathf.Max(hunted.Best, cleared);
        Flush();
        return given;
    }

    // A ring cleared to the end, its rewards taken at once for one of today's runs: as a run clearing every round again.
    public List<Prize> SkipHunt(HuntDef hunt) =>
        HuntCleared(hunt) && SpendHuntTurn(hunt) ? EndHunt(hunt, hunt.rounds.Length) : new List<Prize>();

    public void DebugHunt(HuntDef hunt, int best)
    {
        Of(hunt).Best = Mathf.Clamp(best, 0, hunt.rounds.Length);
        Flush();
    }

    public void DebugHuntTurns(HuntDef hunt)
    {
        var hunted = Of(hunt);
        hunted.Played = hunted.Ads = 0;
        Flush();
    }

    // "chapter:best:day:played:ads" joined by ';'.
    void SaveHunts(SaveBag bag) => bag.Set("hunts", string.Join(";",
        System.Linq.Enumerable.Select(_hunts, h => $"{h.Key}:{h.Value.Best}:{h.Value.Day}:{h.Value.Played}:{h.Value.Ads}")));

    void LoadHunts(SaveBag bag)
    {
        _hunts.Clear();
        foreach (var entry in bag.Get("hunts", "").Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length == 5 && int.TryParse(p[1], out int best) && int.TryParse(p[2], out int day) && int.TryParse(p[3], out int played)
                && int.TryParse(p[4], out int ads))
                _hunts[p[0]] = new Hunted { Best = best, Day = day, Played = played, Ads = ads };
        }
    }
}
