using System.Linq;
using Core.UI;
using UnityEngine.UIElements;

// The player level reached, over the whole screen, what it gives and the room it added on the ship (Docs/design/UI_DESIGN.md, Player level-up).
public sealed class LevelUpPopup : VisualElement
{
    // Several levels gained at once are told as one: the last of them, with the gifts of all.
    public LevelUpPopup(CardCollection cards, IUISystem ui)
    {
        this.StretchToParentSize();
        AddToClassList("kit");
        AddToClassList("level-up");

        var back = Part("kit-dimmer");
        Reveal.Fade(back, 0f, .35f);
        Add(Reveal.Confetti(.95f));

        var title = Words(L.Text("reward.levelUp"), "level-up__title");
        Reveal.Drop(title, .35f, .3f);
        var number = Words(cards.PlayerLevel.ToString(), "level-up__number");
        Reveal.Slam(number, .7f, .38f);

        int energy = Enumerable.Range(cards.LevelShown + 1, cards.PlayerLevel - cards.LevelShown).Sum(cards.EnergyMaxAt);
        var gifts = Part("level-up__gift");
        gifts.AddToClassList("reward-popup__row");
        const float At = 1.45f;
        var gift = RewardSlot.Energy(energy);
        gifts.Add(gift.Explained(ui));
        Reveal.Land(gift, At, .45f);

        int room = cards.ShipCapacity - cards.ShipCapacityAt(cards.LevelShown);
        if (room > 0) Reveal.Land(Words(L.Text("reward.shipRoom", room), "level-up__room"), At + .3f, .45f);

        var actions = Part("level-up__actions");
        actions.Add(Kit.Button(L.Text("prep.done"), Kit.Role.Green, Kit.Size.HalfAction, () =>
        {
            RemoveFromHierarchy();
            cards.MarkLevelShown();
        }));
        Reveal.Fade(actions, 2f, .7f);
    }

    VisualElement Part(string cls)
    {
        var part = new VisualElement();
        part.AddToClassList(cls);
        Add(part);
        return part;
    }

    Label Words(string text, string cls)
    {
        var words = new Label(text) { pickingMode = PickingMode.Ignore };
        words.AddToClassList(cls);
        Add(words);
        return words;
    }
}
