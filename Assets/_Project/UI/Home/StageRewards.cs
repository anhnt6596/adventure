using System;
using System.Collections.Generic;
using System.Linq;

// What winning a level gives, as tiles: on its first win everything it is sure to give, after that what a win may give, each that may not
// come saying how likely it is when tapped.
public static class StageRewards
{
    public static List<RewardSlot> Of(int level, CardCollection cards, CardBattleConfig config)
    {
        var slots = new List<RewardSlot>();
        var def = config.levels[level];
        bool first = !cards.Won(level);
        void Give(Prize prize)
        {
            if (prize.amount > 0) slots.Add(RewardSlot.Of(prize, config, null, cards));
        }
        Give(new Prize { kind = PrizeKind.DogCoin, amount = first ? config.FirstWinCoins(level) : config.winDogCoins });
        if (first) Give(new Prize { kind = PrizeKind.Gems, amount = config.firstWinGems });
        int xp = first ? config.FirstWinXp(level) : cards.BattleXp(level);
        if (xp > 0) slots.Add(RewardSlot.Xp(xp));

        CardDef Card(string id) => Array.Find(config.deck, c => c != null && c.id == id);
        var sure = new List<Prize>();
        if (first)
        {
            var gift = Card(def.unlockCard);
            if (gift != null && !cards.Owns(gift.id)) slots.Add(RewardSlot.Of(gift));
            foreach (var prize in def.firstWinPrizes) Prize.Gather(sure, prize);
        }
        foreach (var drop in def.shardDrops ?? new ShardDrop[0])
        {
            var card = Card(drop.card);
            if (card == null || !first && drop.chance <= 0f) continue;
            if (first) Prize.Gather(sure, new Prize { kind = PrizeKind.Card, amount = 1, card = drop.card });
            else slots.Add(Chanced(RewardSlot.Shards(card, 1, cards), drop.chance));
        }
        foreach (var prize in sure) Give(prize);

        // As CardCollection.DropItems gives them: the first of the list on the first win, any of them after.
        var items = (def.itemDrops ?? new string[0]).Select(cards.Item).Where(item => item != null).ToList();
        int places = Math.Min(def.itemsPerWin, items.Count);
        float each = first ? 1f : def.itemChance * places / Math.Max(1, items.Count);
        if (each > 0f)
            foreach (var item in first ? items.Take(places) : items) slots.Add(Chanced(RewardSlot.Of(item, 0), each));
        return slots;
    }

    static RewardSlot Chanced(RewardSlot slot, float chance)
    {
        if (chance < 1f) slot.Title += $"\n{chance * 100f:0.##}%";
        return slot;
    }
}
