using System;
using Core.UI;
using UnityEngine.Localization.Settings;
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

    public static void Unlock(VisualElement host, CardDef card, CardCollection cards)
    {
        if (!cards.CanUnlock(card)) return;
        cards.Unlock(card);
        Celebrate(host, card, cards, Reward.Unlock);
    }

    public enum Reward { Unlock, Rank, Promote }

    public static string GradeName(CardDef card, int step)
    {
        string suffix = card.ColorCode(step).Substring(1);
        return L.Text("cards.grade" + card.Grade(step)) + (suffix.Length == 0 ? "" : " +" + suffix);
    }

    // The host outlives collection rebuilds. Detaching the overlay stops its animation.
    public static void Celebrate(VisualElement host, CardDef card, CardCollection cards, Reward reward, Action done = null)
    {
        var stage = new VisualElement { name = "card-reveal" };
        stage.styleSheets.Add(Kit.Style("CardViews"));
        stage.AddToClassList("kit");
        stage.AddToClassList("card-reveal");
        bool promote = reward == Reward.Promote;
        bool rank = reward == Reward.Rank;
        stage.EnableInClassList("reveal-promote", promote);
        stage.EnableInClassList("reveal-rank", rank);
        host.Add(stage);
        Light(stage, "reveal-glow");
        stage.Add(Reveal.Rays());
        stage.Add(Reveal.Weather(false));
        var ribbon = Reveal.Ribbon(L.Text(promote ? "cards.promoted" : rank ? "cards.ranked" : "cards.newCard"));
        stage.Add(ribbon);
        var holder = Add(stage, "reveal-holder");
        var portrait = Card(card, cards, 1.62f);
        portrait.pickingMode = PickingMode.Ignore;
        holder.Add(portrait);
        var frame = portrait.Q(className: "card__face");
        var code = portrait.Q<Label>(className: "card__code");
        int step = cards.Color(card.id);
        void SetGrade(int at)
        {
            frame.RemoveFromClassList(GradeClass(card, step));
            frame.RemoveFromClassList(GradeClass(card, step - 1));
            frame.AddToClassList(GradeClass(card, at));
            code.text = card.ColorCode(at);
        }
        if (promote) SetGrade(step - 1);
        var identity = Add(stage, "reveal-identity");
        if (!rank && !promote && card.kind == CardKind.Admiral)
            identity.Add(Text(L.Text("cards.admiral"), "reveal-caption"));
        var name = Text(NameOf(card), "reveal-name");
        if (!rank) identity.Add(name);
        var dots = Add(identity, "reveal-dots");
        if (promote)
            identity.Add(Text(L.Text("cards.transition", GradeName(card, step - 1), GradeName(card, step)), "reveal-caption"));
        else
            for (int i = 0; i < cards.Rank(card.id); ++i) Add(dots, "collection-dot");
        if (rank) identity.Add(name);
        var hint = Text(L.Text("cards.continue"), "reveal-continue");
        hint.AddToClassList("body-text");
        stage.Add(hint);

        float t = 0;
        bool landed = false;
        holder.style.scale = ribbon.style.scale = Reveal.Pop(0);
        hint.style.opacity = identity.style.opacity = 0;
        stage.schedule.Execute(timer =>
        {
            t += timer.deltaTime * 0.001f;
            if (landed) return;
            ribbon.style.scale = Reveal.Pop(t / 0.42f);
            holder.style.scale = Reveal.Pop((t - 0.12f) / 0.52f);
            identity.style.opacity = Mathf.Clamp01((t - 0.4f) * 3);
            for (int i = 0; i < dots.childCount; i++)
                dots[i].style.scale = Reveal.Pop((t - 0.45f - i * 0.12f) / 0.43f);
            if (promote && t >= 1.05f && code.text != card.ColorCode(step)) SetGrade(step);
            hint.style.opacity = Mathf.Clamp01((t - (promote ? 1.05f : 0.72f)) * 4);
            landed = t >= 2.2f;
        }).Every(Kit.EachFrame);
        stage.RegisterCallback<ClickEvent>(evt =>
        {
            evt.StopPropagation();
            stage.RemoveFromHierarchy();
            done?.Invoke();
        });
    }

    // On the top edge of the card of the admiral who goes into battle.
    public static VisualElement ChosenTag()
    {
        var tag = Text(L.Text("cards.chosen"), "tag");
        tag.AddToClassList("card__chosen");
        return tag;
    }

    public static string NameOf(CardDef card) => LocalizedName("card.name." + card.id, card.displayName);

    // A line of the card's life, for fun; what it does is told elsewhere. Null for one without a text.
    public static string StoryOf(CardDef card) => LocalizedName("card.story." + card.id, null);

    // The icon of a number a card has, by the key of its name; null for one without.
    public static string StatIcon(string key) => key switch
    {
        "cards.health" or "cards.wallHealth" => "icon--stat-health",
        "cards.power" or "cards.damage" or "cards.damageEach" => "icon--stat-power",
        "cards.attackSpeed" => "icon--stat-speed",
        "cards.range" => "icon--stat-range",
        "cards.armor" => "icon--stat-armor",
        "cards.magicResist" => "icon--stat-resist",
        "cards.mana" => "icon--stat-mana",
        _ => null
    };

    // Blows a second.
    public static string Pace(float attackSpeed) => $"{attackSpeed:0.##}";

    // How far it reaches, in squares of the board.
    public static string Reach(float squares) => $"{squares:0.#}";

    // The share of a blow a defence takes off, in percent: the battle's own sum.
    public static string Cut(float defence) => $"{(1f - Harm.Taken(defence)) * 100f:0}%";

    public static string ItemName(string id, string fallback) => LocalizedName("item.name." + id, fallback);

    public static bool HasItemArt(ItemDef item) => item != null && item.icon != null;

    public static void ApplyItemArt(VisualElement view, ItemDef item)
    {
        view.AddToClassList("item-art");
        view.style.backgroundImage = new StyleBackground(item.icon);
    }

    static string LocalizedName(string key, string fallback)
    {
        var entry = LocalizationSettings.StringDatabase.GetTable(L.DefaultTable)?.GetEntry(key);
        return string.IsNullOrEmpty(entry?.LocalizedValue) ? fallback : entry.LocalizedValue;
    }
    const int Grades = 5;   // W G B P O: the grades the face has colors for

    // zoom: the face's size against its full one. unlock: given, a locked card with enough shards shows UNLOCK in
    // place of its shard bar, doing this. priced: with its meat cost, in a battle that spends meat.
    public static VisualElement Card(CardDef card, CardCollection cards, float zoom = 1f, Action unlock = null, bool priced = false)
    {
        bool owned = cards.Owns(card.id);
        int step = cards.Color(card.id);
        bool cost = priced && HasCost(card);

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
            bool illustrated = CardPortrait.HasIllustration(card);
            var picture = new Image { image = portrait, scaleMode = illustrated ? ScaleMode.ScaleAndCrop : ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            if (illustrated) picture.style.top = picture.style.bottom = 0;
            picture.AddToClassList("card__portrait");
            art.Add(picture);
        }
        else
        {
            string name = NameOf(card);
            art.Add(Text(string.IsNullOrEmpty(name) ? "?" : name.Substring(0, 1), "card__glyph"));
        }
        if (owned && card.HasLevels) art.Add(Text(cards.Level(card.id).ToString(), "card__level"));
        if (!owned)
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
                var button = Kit.Button(L.Text("cards.unlock"), Kit.Role.Green, Kit.Size.Medium, unlock);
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
            meat.Add(Text(cards.CostOf(card).ToString(), "card__cost"));
        }
        return root;
    }

    // An owned card with its shards toward the next star under it, or MAX at the top; a card not had yet carries its
    // shards on its face.
    public static VisualElement Slot(CardDef card, CardCollection cards, out VisualElement face, float zoom = 1f)
    {
        var slot = new VisualElement();
        slot.AddToClassList("card-slot");
        face = Card(card, cards, zoom);
        slot.Add(face);
        if (!cards.Owns(card.id)) return slot;
        var bar = ShardBar(card, cards);
        bar.AddToClassList("card-slot__shards");
        slot.Add(bar);
        return slot;
    }

    // A card's shards toward its next star, or toward unlocking it.
    public static VisualElement ShardBar(CardDef card, CardCollection cards)
    {
        int need = cards.UnlockShards(card);
        if (cards.Owns(card.id) && !cards.NextRankShards(card, out need)) return ShardBar(0, 0);
        return ShardBar(cards.Shards(card.id), need);
    }

    // have/need, filled as far as have goes; MAX when need is 0.
    public static VisualElement ShardBar(int have, int need)
    {
        var bar = new VisualElement { pickingMode = PickingMode.Ignore };
        bar.AddToClassList("shard-bar");
        // What fills it is cut to the bar's round ends; the words are not: the accents of capitals rise over its edge.
        var fill = Add(Add(bar, "shard-bar__mask"), "shard-bar__fill");
        fill.style.width = Length.Percent(need > 0 ? Mathf.Clamp01(have / (float)need) * 100f : 100f);
        Add(fill, "shard-bar__fill-strip");
        bar.Add(Text(need > 0 ? $"{have}/{need}" : L.Text("cards.max"), "shard-bar__text"));
        return bar;
    }

    // Troops, structures and spells are paid for in meat; passive cards are never played.
    public static bool HasCost(CardDef card) => card.Group == CardGroup.FrontLine && card.kind != CardKind.Passive;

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
