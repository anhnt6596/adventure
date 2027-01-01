using System;
using Core.UI;
using UnityEngine.UIElements;

// The game's bubble with a point at its foot, one look for all of them (.bubble in Kit.uss).
// To say what a thing tapped is, or why not: Bubble.Say(ui, over, text), its point on the thing, until the next press elsewhere
// or a moment has passed. For one that stays and holds something of its own (a label on the island, a button, a mark over a
// head): Bubble.Frame(element), or the classes bubble and bubble__tail in UXML.
public sealed class Bubble : BaseTooltip
{
    const float Seconds = 3f;

    readonly Label _text, _detail;

    protected override float Gap => 20f;

    public Bubble(VisualElement root) : base(root) =>
        (_text, _detail) = (root.Q<Label>("text"), root.Q<Label>("detail"));

    public static void Frame(VisualElement on)
    {
        on.AddToClassList("bubble");
        var tail = new VisualElement { pickingMode = PickingMode.Ignore };
        tail.AddToClassList("bubble__tail");
        on.Insert(0, tail);
    }

    // Words in a frame that may not hold them all: what does not fit is cut with "...", and a tap then says the whole.
    public static void Rest(Label label, Func<IUISystem> ui)
    {
        label.AddToClassList("cut-short");
        Kit.Tap(label, () =>
        {
            if (label.isElided) Say(ui(), label, null, label.text);
        }, press: false);
    }

    static void Put(Label label, string text)
    {
        label.text = text;
        label.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
    }

    // text: a name, a number. detail: what explains it, under it in the body font; alone (text null) for a whole sentence.
    public static void Say(IUISystem ui, VisualElement over, string text, string detail = null)
    {
        var bubble = ui.Show<Bubble>();
        Put(bubble._text, text);
        Put(bubble._detail, detail != null && detail.StartsWith("<line") ? detail : Kit.Lines(detail));
        bubble.SetAnchor(over);
        bubble.AutoHideIn(Seconds);
    }
}
