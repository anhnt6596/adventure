using UnityEngine;
using UnityEngine.UIElements;

// A card as the menus draw it, in the shape the card games use: a framed portrait whose frame is the card's rarity,
// the gold cost in a drop at the top-left, a placeholder picture (the kind's colour and the name's initial) until
// there is art, and a level ribbon along the bottom. Under it, in a full slot, the card's name and its shards
// toward the next level, green once an upgrade is ready. Styled by HomeView.uss.
public static class CardFace
{
    // The bare card: the frame and what is on it.
    public static VisualElement Card(CardDef card, CardCollection cards, bool small = false)
    {
        bool owned = cards.Owns(card.id);
        var face = new VisualElement();
        face.AddToClassList("card");
        face.AddToClassList(RarityClass(card.rarity));
        face.EnableInClassList("card--small", small);
        face.EnableInClassList("card--locked", !owned);

        var art = Add(face, "card__art");
        art.AddToClassList(ArtClass(card.kind));
        var portrait = CardPortrait.For(card);
        if (portrait != null)
        {
            var picture = new Image { image = portrait, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            picture.style.width = picture.style.height = Length.Percent(100);
            art.Add(picture);
        }
        else art.Add(Text(string.IsNullOrEmpty(card.displayName) ? "?" : card.displayName.Substring(0, 1), "card__glyph"));
        face.Add(Text(KindName(card.kind), "card__kind"));
        bool guard = card.kind == CardKind.Guard;
        if (!guard && card.kind != CardKind.Passive) face.Add(Text(card.CostAt(Mathf.Max(1, cards.Level(card.id))).ToString(), "card__cost"));

        // A card the player can unlock or level up now says so in its corner.
        if (!small && cards.Actionable(card)) face.Add(Text("!", "card__notice"));

        var ribbon = Add(face, "card__ribbon");
        ribbon.Add(Text(!owned ? "Locked" : guard ? "Guard" : $"Level {cards.Level(card.id)}", "card__level"));
        return face;
    }

    // The card in a collection slot: the card and its shard bar. No name: the player knows cards by their picture.
    public static VisualElement Slot(CardDef card, CardCollection cards, out VisualElement face)
    {
        var slot = new VisualElement();
        slot.AddToClassList("card-slot");
        face = Card(card, cards);
        slot.Add(face);
        if (card.kind == CardKind.Guard) return slot;

        // Owned: toward the next level. Not had yet: toward unlocking it.
        bool owned = cards.Owns(card.id);
        int need = cards.UnlockShards;
        bool more = !owned || cards.NextCost(card, out need, out _);
        int have = cards.Shards(card.id);
        var track = Add(slot, "shards");
        var fill = Add(track, "shards__fill");
        fill.EnableInClassList("shards__fill--ready", more && have >= need);
        fill.style.width = Length.Percent(more ? Mathf.Clamp01(have / (float)need) * 100f : 100f);
        track.Add(Text(more ? (have >= need ? $"▲ {have} / {need}" : $"{have} / {need}") : "MAX", "shards__count"));
        return slot;
    }

    static VisualElement Add(VisualElement parent, string cls)
    {
        var e = new VisualElement();
        e.AddToClassList(cls);
        parent.Add(e);
        return e;
    }

    static Label Text(string text, string cls)
    {
        var l = new Label(text);
        l.AddToClassList(cls);
        return l;
    }

    static string RarityClass(CardRarity rarity) => rarity switch
    {
        CardRarity.Rare => "card--rare",
        CardRarity.Epic => "card--epic",
        CardRarity.Legendary => "card--legendary",
        _ => "card--common",
    };

    static string ArtClass(CardKind kind) => kind switch
    {
        CardKind.Troop => "art--troop",
        CardKind.Camp => "art--camp",
        CardKind.Tower => "art--tower",
        CardKind.Roller => "art--spell",
        _ => "art--economy",
    };

    static string KindName(CardKind kind) => kind switch
    {
        CardKind.Troop => "TROOP",
        CardKind.Camp => "CAMP",
        CardKind.Tower => "TOWER",
        CardKind.Roller => "SPELL",
        CardKind.Guard => "GUARD",
        CardKind.Passive => "PASSIVE",
        _ => "ECONOMY",
    };
}
