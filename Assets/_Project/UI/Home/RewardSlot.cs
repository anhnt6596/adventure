using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// One reward, the same tile wherever rewards are laid out (results, battle preparation, level up,
// chests, daily gifts): its picture and how
// many. A screen may give it another size and colour through its own style sheet.
public sealed class RewardSlot : VisualElement
{
    const float TipTime = 3f, TipWidth = 332f;

    // What it is, in words.
    public string Title { get; set; }
    // The id of the item or card it is of; null for the rest.
    public string Id { get; private set; }

    RewardSlot(string kind, VisualElement picture, string title, int amount)
    {
        Title = title;
        AddToClassList("reward-slot");
        AddToClassList("reward-slot--" + kind);
        var strip = new VisualElement { pickingMode = PickingMode.Ignore };
        strip.AddToClassList("reward-slot__strip");
        Add(strip);
        picture.pickingMode = PickingMode.Ignore;
        picture.AddToClassList(picture is Label ? "reward-slot__word" : "reward-slot__picture");
        Add(picture);
        if (amount > 0) Count(amount.ToString("N0"));
    }

    // Its picture fills the window of a coloured frame: an item's and a card's shards alike.
    RewardSlot Framed(string colour)
    {
        AddToClassList("reward-slot--framed");
        AddToClassList(colour);
        this.Q(className: "reward-slot__picture")?.AddToClassList("reward-slot__window");
        return this;
    }

    void Count(string text)
    {
        var count = new Label(text) { pickingMode = PickingMode.Ignore };
        count.AddToClassList("reward-slot__count");
        Add(count);
    }

    public static RewardSlot Coins(int amount) => Of(new Prize { kind = PrizeKind.DogCoin, amount = amount }, null);
    public static RewardSlot Gems(int amount) => Of(new Prize { kind = PrizeKind.Gems, amount = amount }, null);
    public static RewardSlot Energy(int amount)
    {
        var picture = new VisualElement();
        picture.AddToClassList("icon--energy");
        return new RewardSlot("energy", picture, L.Text("reward.energy"), amount);
    }

    public static RewardSlot Xp(int amount) => new RewardSlot("xp", new Label("XP"), L.Text("prep.xp"), amount);

    // Shards of a card: the middle of its picture in a frame of its grade's colour. cards: whose card it is, for the
    // grade it has reached; without it, the grade it starts at.
    public static RewardSlot Shards(CardDef card, int amount, CardCollection cards = null)
    {
        var picture = new VisualElement();
        picture.style.backgroundImage = CardPortrait.For(card);
        return new RewardSlot("shard", picture, L.Text("hud.shards", CardFace.NameOf(card)), amount) { Id = card.id }
            .Framed(CardFace.GradeClass(card, cards?.Color(card.id) ?? 0));
    }

    // card: the card a card prize gave, or the item an item prize gave, when known. An item not known yet is a "?" on its tier's colour.
    public static RewardSlot Of(Prize prize, CardBattleConfig config, string card = null, CardCollection cards = null)
    {
        if (PrizeIcon.CardOf(prize, config, card) is CardDef def) return Shards(def, prize.amount, cards);
        if (prize.kind == PrizeKind.Energy) return Energy(prize.amount);
        if (prize.kind == PrizeKind.Xp) return Xp(prize.amount);
        if (prize.kind == PrizeKind.Item)
        {
            if (PrizeIcon.ItemOf(prize, config, card) is ItemDef item) return Of(item, prize.amount);
            var hidden = new RewardSlot("item", new Label("?"), PrizeText.Name(prize, config), prize.amount == 1 ? 0 : prize.amount);
            hidden.AddToClassList("reward-slot--unknown");
            hidden.AddToClassList("reward-slot--tier" + (cards?.TierOf(prize) ?? prize.tier));
            return hidden;
        }
        string kind = prize.kind switch
        {
            PrizeKind.DogCoin => "coin",
            PrizeKind.Gems => "gem",
            PrizeKind.Chest => "chest",
            _ => "card"
        };
        return new RewardSlot(kind, PrizeIcon.Of(prize, config, card), PrizeText.Name(prize, config, card), prize.amount);
    }

    // A whole card, new to the player.
    public static RewardSlot Of(CardDef card)
    {
        var picture = new VisualElement();
        picture.AddToClassList("prize-card");
        picture.style.backgroundImage = CardPortrait.For(card);
        return new RewardSlot("card", picture, L.Text("hud.card", CardFace.NameOf(card)), 0);
    }

    // In a frame of its tier's colour. A single one goes without its number.
    public static RewardSlot Of(ItemDef item, int amount)
    {
        if (amount == 1) amount = 0;
        string name = CardFace.ItemName(item.id, item.displayName);
        VisualElement picture;
        if (CardFace.HasItemArt(item)) CardFace.ApplyItemArt(picture = new VisualElement(), item);
        else picture = new Label(string.Concat(name.Split(' ').Where(w => w.Length > 0).Take(2).Select(w => w[0])));
        return new RewardSlot("item", picture, name, amount) { Id = item.id }.Framed("reward-slot--tier" + item.tier);
    }

    // An item as the bag has it: by its full name while it has no picture, and with these words for its number, one too.
    public static RewardSlot Named(ItemDef item, string count = null)
    {
        var slot = Of(item, 0);
        if (!CardFace.HasItemArt(item))
        {
            var name = slot.Q<Label>(className: "reward-slot__word");
            name.text = slot.Title;
            name.RemoveFromClassList("reward-slot__word");
            name.AddToClassList("reward-slot__name");
            name.AddToClassList("body-text--strong");
        }
        if (count != null) slot.Count(count);
        return slot;
    }

    // A tap says what it is, in a bubble over it on the host, until the next press or a moment has passed.
    public RewardSlot Explained(VisualElement host)
    {
        RegisterCallback<ClickEvent>(e => e.StopPropagation());
        Kit.Tap(this, () => Say(host, this, Title));
        return this;
    }

    // That bubble, over anything.
    public static void Say(VisualElement host, VisualElement over, string text)
    {
        var tip = new Label(text) { pickingMode = PickingMode.Ignore };
        tip.AddToClassList("reward-tip");
        tip.AddToClassList("body-text");
        var top = host.WorldToLocal(new Vector2(over.worldBound.center.x, over.worldBound.yMin));
        tip.style.width = TipWidth;
        tip.style.left = Mathf.Clamp(top.x - TipWidth * .5f, 10f, Mathf.Max(10f, host.layout.width - TipWidth - 10f));
        tip.style.bottom = host.layout.height - top.y + 8f;
        host.Add(tip);
        host.RegisterCallbackOnce<PointerDownEvent>(_ => tip.RemoveFromHierarchy(), TrickleDown.TrickleDown);
        tip.schedule.Execute(tip.RemoveFromHierarchy).StartingIn((long)(TipTime * 1000f));
    }
}
