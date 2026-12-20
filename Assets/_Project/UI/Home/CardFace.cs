using System;
using UnityEngine;
using UnityEngine.UIElements;

// The card face (Docs/design/UI_DESIGN.md, Card): the portrait in a frame of the card's color grade, the meat cost over the
// top-left corner, the rank dots in a pocket at the top-right, the level in the bottom-left corner and the grade code
// in a tab at the bottom-right. A card not had yet is greyed with a padlock over it, shows its start stars, and its
// shards toward unlocking along the bottom. Styled by Kit.uss.
public static class CardFace
{
    public const float Width = 224f, Height = 280f;
    const int MaxDots = 6;
    const int Grades = 5;   // W G B P O: the grades the face has colors for

    // zoom: the face's size against its full one. unlock: given, a locked card with enough shards shows UNLOCK in
    // place of its shard bar, doing this.
    public static VisualElement Card(CardDef card, CardCollection cards, float zoom = 1f, Action unlock = null)
    {
        bool owned = cards.Owns(card.id);
        int step = cards.Color(card.id);
        bool cost = HasCost(card);

        var root = new VisualElement();
        root.AddToClassList("card");
        root.style.width = Width * zoom;
        root.style.height = Height * zoom;
        var face = Add(root, "card__face");
        face.pickingMode = PickingMode.Ignore;
        if (!Mathf.Approximately(zoom, 1f)) face.style.scale = new Scale(new Vector3(zoom, zoom, 1f));
        face.AddToClassList(owned ? GradeClass(card, step) : "card--locked");

        if (cost) Add(face, "card__meat-outer");
        var frame = Add(face, "card__frame");
        frame.EnableInClassList("card__frame--cost", cost);
        Add(frame, "card__strip");
        var art = Add(frame, "card__art");
        Light(art, "card__light");
        var portrait = CardPortrait.For(card);
        if (portrait != null)
        {
            var picture = new Image { image = portrait, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            picture.AddToClassList("card__portrait");
            art.Add(picture);
        }
        else art.Add(Text(string.IsNullOrEmpty(card.displayName) ? "?" : card.displayName.Substring(0, 1), "card__glyph"));
        if (owned) art.Add(Text(cards.Level(card.id).ToString(), "card__level"));
        else
        {
            Add(art, "card__grey");
            Add(art, "card__lock").AddToClassList("icon--lock");
        }

        var dots = Add(face, "card__dots");
        int stars = Mathf.Min(MaxDots, owned ? cards.Rank(card.id) : Mathf.Max(1, card.startStars));
        for (int i = 0; i < stars; i++) Add(dots, "card__dot");

        if (owned) face.Add(Text(card.ColorCode(step), "card__code"));
        else
        {
            int have = cards.Shards(card.id), need = cards.UnlockShards(card);
            if (unlock != null && have >= need)
            {
                var button = Kit.Button("UNLOCK", Kit.Role.Green, Kit.Size.Medium, unlock);
                button.AddToClassList("card__unlock");
                Kit.Invite(button);
                // A tap on UNLOCK is not a tap on the card.
                button.RegisterCallback<ClickEvent>(e => e.StopPropagation());
                face.Add(button);
            }
            else
            {
                var bar = ShardBar(have, need);
                bar.AddToClassList("card__shards");
                face.Add(bar);
            }
        }

        if (cost)
        {
            var meat = Add(face, "card__meat");
            meat.Add(Text(card.CostAt(Mathf.Max(1, cards.Level(card.id))).ToString(), "card__cost"));
        }
        return root;
    }

    // An owned card with its shards toward the next star under it, or MAX at the top; a card not had yet carries its
    // shards on its face. Guard cards have no stars to raise.
    public static VisualElement Slot(CardDef card, CardCollection cards, out VisualElement face, float zoom = 1f)
    {
        var slot = new VisualElement();
        slot.AddToClassList("card-slot");
        face = Card(card, cards, zoom);
        slot.Add(face);
        if (card.kind == CardKind.Guard || !cards.Owns(card.id)) return slot;
        var bar = cards.NextRankShards(card, out int need) ? ShardBar(cards.Shards(card.id), need) : ShardBar(0, 0);
        bar.AddToClassList("card-slot__shards");
        slot.Add(bar);
        return slot;
    }

    // have/need, filled as far as have goes; MAX when need is 0.
    public static VisualElement ShardBar(int have, int need)
    {
        var bar = new VisualElement { pickingMode = PickingMode.Ignore };
        bar.AddToClassList("shard-bar");
        var fill = Add(bar, "shard-bar__fill");
        fill.style.width = Length.Percent(need > 0 ? Mathf.Clamp01(have / (float)need) * 100f : 100f);
        Add(fill, "shard-bar__fill-strip");
        bar.Add(Text(need > 0 ? $"{have}/{need}" : "MAX", "shard-bar__text"));
        return bar;
    }

    // Troops, structures and spells are paid for in meat; passive and guard cards are never played.
    public static bool HasCost(CardDef card) => card.kind != CardKind.Guard && card.kind != CardKind.Passive;

    public static string GradeClass(CardDef card, int step) => $"card--g{Mathf.Clamp(card.Grade(step), 0, Grades - 1)}";

    // The soft light behind a picture.
    public static VisualElement Light(VisualElement parent, string cls)
    {
        var light = Add(parent, cls);
        light.style.backgroundImage = new StyleBackground(Kit.Glow);
        return light;
    }

    static VisualElement Add(VisualElement parent, string cls)
    {
        var e = new VisualElement { pickingMode = PickingMode.Ignore };
        e.AddToClassList(cls);
        parent.Add(e);
        return e;
    }

    static Label Text(string text, string cls)
    {
        var l = new Label(text) { pickingMode = PickingMode.Ignore };
        l.AddToClassList(cls);
        return l;
    }
}
