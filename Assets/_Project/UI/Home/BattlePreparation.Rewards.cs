using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

sealed partial class BattlePreparation
{
    void Rewards(VisualElement parent)
    {
        var rewards = new List<Func<RewardSlot>>();
        var def = _config.levels[_level];
        bool first = !_cards.LevelOpen(_level + 1);
        void Give(Prize prize)
        {
            if (prize.amount > 0) rewards.Add(() => RewardSlot.Of(prize, _config));
        }
        Give(new Prize { kind = PrizeKind.DogCoin, amount = first ? _config.FirstWinCoins(_level) : _config.winDogCoins });
        int xp = first ? _config.firstWinXp : _config.winXp;
        if (xp > 0) rewards.Add(() => RewardSlot.Xp(xp));
        if (first) Give(new Prize { kind = PrizeKind.Gems, amount = _config.firstWinGems });

        var sure = new List<Prize>();
        if (first && _cards.OpenLevels < _config.stageSize)
        {
            var gift = Def(def.unlockCard);
            if (gift != null && !_cards.Owns(gift.id)) rewards.Add(() => RewardSlot.Of(gift));
            foreach (var prize in def.firstWinPrizes) Prize.Gather(sure, prize);
        }
        if (def.shardDrops != null)
            foreach (var drop in def.shardDrops)
            {
                var card = Def(drop.card);
                if (card == null || !first && drop.chance <= 0) continue;
                if (first) Prize.Gather(sure, new Prize { kind = PrizeKind.Card, amount = 1, card = drop.card });
                else rewards.Add(() => Chanced(RewardSlot.Shards(card, 1, _cards), drop.chance));
            }
        foreach (var prize in sure) Give(prize);
        var items = def.itemDrops.Select(_cards.Item).Where(item => item != null).ToList();
        int places = Mathf.Min(def.itemsPerWin, items.Count);
        float each = first ? 1f : def.itemChance * places / Mathf.Max(1, items.Count);
        if (each > 0f)
            foreach (var item in first ? items.Take(places) : items) rewards.Add(() => Chanced(RewardSlot.Of(item, 0), each));

        var strip = Box(parent, "pr-rewards");
        bool overflow = rewards.Count > 6;
        foreach (var reward in rewards.Take(overflow ? 5 : rewards.Count)) strip.Add(reward().Explained(_canvas));
        if (!overflow) return;
        var more = Box(strip, "reward-slot", () =>
        {
            var shade = Box(_canvas, "pr-shade");
            shade.RegisterCallback<ClickEvent>(_ => shade.RemoveFromHierarchy());
            var modal = Box(shade, "pr-all");
            Text(modal, "pr-title", L.Text("prep.loot"));
            var grid = Scroll(modal, "pr-loot-grid");
            foreach (var reward in rewards) grid.Add(reward().Explained(_canvas));
            ButtonAt(modal, "pr-ok", L.Text("prep.done"), shade.RemoveFromHierarchy);
        });
        Text(more, "pr-white", "\u2022\u2022\u2022").AddToClassList("body-text");
    }

    // A reward that may not come says how likely it is, when tapped.
    static RewardSlot Chanced(RewardSlot slot, float chance)
    {
        if (chance < 1) slot.Title += $"\n{chance * 100:0.##}%";
        return slot;
    }
}
