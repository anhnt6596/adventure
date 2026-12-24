using System;
using System.Collections.Generic;
using System.Linq;
using Core.Save;
using UnityEngine;
using Random = UnityEngine.Random;

// What the home fishers have caught: each has a bucket that fills by itself with the clock, the game open or not, and
// stands still once full until the player empties it.
public partial class CardCollection
{
    sealed class Bucket
    {
        public long Since;    // UTC ticks: when the catch being waited for began
        public int Catches;
        public readonly List<Prize> Held = new List<Prize>();   // alike ones together, each card settled
    }

    readonly Dictionary<string, Bucket> _buckets = new Dictionary<string, Bucket>();

    // The one who fishes at the home island now; null before the player has any.
    public CardDef Fisher => _config.deck.FirstOrDefault(c => c != null && c.kind == CardKind.Fishing && Owns(c.id));

    int FisherLevel(CardDef card) => Mathf.Max(1, Level(card.id));

    // Seconds between catches, at the card's level and stars.
    public float CatchEvery(CardDef card) =>
        Mathf.Max(1f, card.fishing.every * (1f - card.Perk(FisherLevel(card), PerkKind.Interval)) / (1f + RankStats(card)));

    public int BucketSize(CardDef card) => Mathf.Max(1,
        Mathf.RoundToInt((card.fishing.bucket + card.Perk(FisherLevel(card), PerkKind.BucketSize)) * (1f + RankStats(card))));

    public int BucketCatches(CardDef card) => Filled(card).Catches;
    public IReadOnlyList<Prize> BucketHeld(CardDef card) => Filled(card).Held;

    // Seconds until the next catch; 0 with the bucket full.
    public float NextCatchIn(CardDef card)
    {
        var bucket = Filled(card);
        if (bucket.Catches >= BucketSize(card)) return 0f;
        return Mathf.Max(0f, CatchEvery(card) - (float)TimeSpan.FromTicks(DateTime.UtcNow.Ticks - bucket.Since).TotalSeconds);
    }

    Bucket Filled(CardDef card)
    {
        long now = DateTime.UtcNow.Ticks, step = TimeSpan.FromSeconds(CatchEvery(card)).Ticks;
        // A new fisher has his first catch in already.
        if (!_buckets.TryGetValue(card.id, out var bucket)) _buckets[card.id] = bucket = new Bucket { Since = now - step };
        if (bucket.Since > now) bucket.Since = now;   // the clock was set back
        int size = BucketSize(card), before = bucket.Catches;
        for (; bucket.Catches < size && now - bucket.Since >= step; bucket.Since += step) Catch(card, bucket);
        if (bucket.Catches >= size) bucket.Since = now;
        // Kept at once, without a Changed: this runs while the screens read the bucket.
        if (bucket.Catches != before) _save.Save(SaveKey);
        return bucket;
    }

    void Catch(CardDef card, Bucket bucket)
    {
        bucket.Catches++;
        var all = card.fishing.prizes;
        if (all.Length == 0) return;
        float roll = Random.value * all.Sum(p => p.weight);
        var prize = all[all.Length - 1].prize;
        foreach (var p in all)
        {
            if (roll < p.weight) { prize = p.prize; break; }
            roll -= p.weight;
        }
        if (prize.kind == PrizeKind.RandomCard)
        {
            prize.card = RollCard(prize.stars);
            if (prize.card == null) return;
            prize.kind = PrizeKind.Card;
        }
        if (Random.value < card.Perk(FisherLevel(card), PerkKind.DoubleYield)) prize.amount *= 2;
        int at = bucket.Held.FindIndex(p => p.kind == prize.kind && (p.card ?? "") == (prize.card ?? "") && (p.chest ?? "") == (prize.chest ?? ""));
        if (at < 0) bucket.Held.Add(prize);
        else
        {
            prize.amount += bucket.Held[at].amount;
            bucket.Held[at] = prize;
        }
    }

    // All of it into the player's stores: what there was.
    public List<Prize> EmptyBucket(CardDef card)
    {
        var bucket = Filled(card);
        var held = bucket.Held.ToList();
        if (bucket.Catches == 0) return held;
        foreach (var prize in held) Give(prize);
        bucket.Held.Clear();
        bucket.Catches = 0;
        Flush();
        return held;
    }

    // Test cheats, from the editor's fishing window: so many catches as if their time had passed, or none at all.
    public void DebugCatch(CardDef card, int catches)
    {
        Filled(card).Since -= TimeSpan.FromSeconds(CatchEvery(card)).Ticks * catches;
        Filled(card);
        Flush();
    }

    public void DebugThrowBack(CardDef card)
    {
        _buckets[card.id] = new Bucket { Since = DateTime.UtcNow.Ticks };
        Flush();
    }

    // "card:since:catches:prize,prize..." joined by ';', a prize as "kind/amount/its card or chest".
    void SaveFishing(SaveBag bag) => bag.Set("buckets", string.Join(";", _buckets.Select(b =>
        $"{b.Key}:{b.Value.Since}:{b.Value.Catches}:{string.Join(",", b.Value.Held.Select(p => $"{p.kind}/{p.amount}/{(p.kind == PrizeKind.Chest ? p.chest : p.card)}"))}")));

    void LoadFishing(SaveBag bag)
    {
        _buckets.Clear();
        foreach (var entry in bag.Get("buckets", "").Split(';'))
        {
            var p = entry.Split(':');
            if (p.Length != 4 || !long.TryParse(p[1], out long since) || !int.TryParse(p[2], out int catches)) continue;
            var bucket = new Bucket { Since = since, Catches = catches };
            foreach (var held in p[3].Split(','))
            {
                var h = held.Split('/');
                if (h.Length != 3 || !Enum.TryParse(h[0], out PrizeKind kind) || !int.TryParse(h[1], out int amount)) continue;
                bucket.Held.Add(new Prize { kind = kind, amount = amount, stars = 1,
                    card = kind == PrizeKind.Card ? h[2] : null, chest = kind == PrizeKind.Chest ? h[2] : null });
            }
            _buckets[p[0]] = bucket;
        }
    }
}
