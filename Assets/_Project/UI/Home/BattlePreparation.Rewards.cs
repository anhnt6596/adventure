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
        Give(new Prize { kind = PrizeKind.DogCoin, amount = first ? _config.firstWinDogCoins : _config.winDogCoins });
        int xp = first ? _config.firstWinXp : _config.winXp;
        if (xp > 0) rewards.Add(() => RewardSlot.Xp(xp));
        if (first) Give(new Prize { kind = PrizeKind.Gems, amount = _config.firstWinGems });

        if (first && _cards.OpenLevels < _config.stageSize)
        {
            var gift = Def(def.unlockCard);
            if (gift != null && !_cards.Owns(gift.id)) rewards.Add(() => RewardSlot.Of(gift));
            if (_config.chests.Any(c => c != null && c.id == def.rewardChest))
                Give(new Prize { kind = PrizeKind.Chest, chest = def.rewardChest, amount = 1 });
            foreach (var prize in def.firstWinPrizes) Give(prize);
        }
        if (def.itemDrops != null)
            foreach (var drop in def.itemDrops)
            {
                var item = _cards.Item(drop.item);
                if (item == null || drop.chance <= 0) continue;
                // First win rolls independently twice. Show probability of at least one copy.
                float p = first ? 1 - (1 - drop.chance) * (1 - drop.chance) : drop.chance;
                rewards.Add(() =>
                {
                    var slot = RewardSlot.Of(item, 0);
                    if (p < 1) slot.Title += $"\n{p * 100:0.##}%";
                    return slot;
                });
            }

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
}
