using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

sealed partial class BattlePreparation
{
    void Rewards(VisualElement parent)
    {
        var rewards = new List<(string title, string icon, int amount, ItemDef item, CardDef card)>();
        var def = _config.levels[_level];
        bool first = !_cards.LevelOpen(_level + 1);
        void Currency(string key, string icon, int n)
        {
            if (n > 0) rewards.Add((L.Text(key), icon, n, null, null));
        }
        Currency("prep.coins", "icon--coin", first ? _config.firstWinDogCoins : _config.winDogCoins);
        Currency("prep.xp", "pr-xp", first ? _config.firstWinXp : _config.winXp);
        if (first) Currency("prep.gems", "icon--gem", _config.firstWinGems);
        void Chest(string id, int n)
        {
            var chest = _config.chests.FirstOrDefault(c => c != null && c.id == id);
            if (chest == null) return;
            string name = id == "basic" || id == "tower" ? L.Text("hud.chest." + id) : chest.displayName;
            rewards.Add((name, "pr-chest", n, null, null));
        }

        if (first && _cards.OpenLevels < _config.stageSize)
        {
            var gift = Def(def.unlockCard);
            if (gift != null && !_cards.Owns(gift.id)) rewards.Add((CardFace.NameOf(gift), "", 0, null, gift));
            Chest(def.rewardChest, 1);
            foreach (var prize in def.firstWinPrizes)
            {
                switch (prize.kind)
                {
                    case PrizeKind.DogCoin: Currency("prep.coins", "icon--coin", prize.amount); break;
                    case PrizeKind.Gems: Currency("prep.gems", "icon--gem", prize.amount); break;
                    case PrizeKind.Chest: Chest(prize.chest, prize.amount); break;
                    default:
                        var card = prize.kind == PrizeKind.Card ? Def(prize.card) : null;
                        rewards.Add((card != null ? L.Text("hud.shards", CardFace.NameOf(card)) : L.Text("prep.random"),
                            "pr-card-icon", prize.amount, null, card));
                        break;
                }
            }
        }
        if (def.itemDrops != null)
            foreach (var drop in def.itemDrops)
            {
                var item = _cards.Item(drop.item);
                if (item == null || drop.chance <= 0) continue;
                // First win rolls independently twice. Show probability of at least one copy.
                float p = first ? 1 - (1 - drop.chance) * (1 - drop.chance) : drop.chance;
                string title = CardFace.ItemName(item.id, item.displayName);
                if (p < 1) title += $"\n{p * 100:0.##}%";
                rewards.Add((title, "pr-item", 0, item, null));
            }

        void Tile(VisualElement row, int i)
        {
            var reward = rewards[i];
            var tile = Box(row, "pr-reward");
            var icon = Box(tile, "pr-loot");
            if (CardFace.HasItemArt(reward.item)) CardFace.ApplyItemArt(icon, reward.item);
            else if (reward.card != null) icon.style.backgroundImage = CardPortrait.For(reward.card);
            else if (reward.icon == "pr-xp") Text(icon, "pr-gold", "XP");
            else if (reward.icon == "pr-item")
                Text(icon, "pr-initial", string.Concat(reward.title.Split('\n')[0].Split(' ')
                    .Where(s => s.Length > 0).Take(2).Select(s => s[0]))).AddToClassList("body-text");
            else icon.AddToClassList(reward.icon);
            if (reward.amount > 0) Text(tile, "pr-quantity", reward.amount.ToString());
            tile.RegisterCallback<ClickEvent>(e =>
            {
                e.StopPropagation();
                _tip?.RemoveFromHierarchy();
                var anchor = _canvas.WorldToLocal(tile.worldBound.center);
                _tip = Text(_canvas, "pr-tip", reward.title);
                _tip.AddToClassList("body-text");
                _tip.style.left = Mathf.Clamp(anchor.x - 166, 10, 1578);
                _tip.style.bottom = 1080 - anchor.y + 53;
                var tip = _tip;
                tip.schedule.Execute(tip.RemoveFromHierarchy).StartingIn(3000);
            });
        }
        var strip = Box(parent, "pr-rewards");
        bool overflow = rewards.Count > 6;
        for (int i = 0; i < (overflow ? 5 : rewards.Count); i++) Tile(strip, i);
        if (!overflow) return;
        var more = Box(strip, "pr-reward", () =>
        {
            var shade = Box(_canvas, "pr-shade");
            shade.RegisterCallback<ClickEvent>(_ => shade.RemoveFromHierarchy());
            var modal = Box(shade, "pr-all");
            Text(modal, "pr-title", L.Text("prep.loot"));
            var grid = Scroll(modal, "pr-loot-grid");
            for (int i = 0; i < rewards.Count; i++) Tile(grid, i);
            ButtonAt(modal, "pr-ok", L.Text("prep.done"), shade.RemoveFromHierarchy);
        });
        Text(more, "pr-white", "•••").AddToClassList("body-text");
    }
}
