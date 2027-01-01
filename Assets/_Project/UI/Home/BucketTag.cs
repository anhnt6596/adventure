using System;
using System.Collections.Generic;
using System.Linq;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// The label over the fisher's bucket: how full it is, there while it holds anything. Tapped, or the boat under it, it
// opens a bubble of what was caught; tapped again it is emptied (HomeView).
public sealed class BucketTag : Button
{
    const float BubbleWidth = 588f, Edge = 20f;
    readonly Label _count, _hint;
    readonly VisualElement _bubble, _row;
    readonly CardBattleConfig _config;
    string _shown;

    public bool IsOpen { get; private set; }

    public BucketTag(CardBattleConfig config, Action tapped) : base(tapped)
    {
        _config = config;
        RemoveFromClassList(ussClassName);
        AddToClassList("island-tag");
        AddToClassList("bucket-tag");
        Bubble.Frame(this);
        Part(this, "island-icon").AddToClassList("icon--bucket");
        Add(_count = Line("island-text"));
        _bubble = Part(this, "bucket-bubble");
        _bubble.AddToClassList("bubble");   // no point of its own: it stands on the label, which has one
        _bubble.pickingMode = PickingMode.Position;
        // It hangs outside the button, which takes only the presses within itself.
        _bubble.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());
        _bubble.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); tapped(); });
        _bubble.Add(new Label(L.Text("fish.bucket")) { name = "bucket-title", pickingMode = PickingMode.Ignore });
        _row = Part(_bubble, "bucket-bubble__row");
        _bubble.Add(_hint = Line("bucket-bubble__hint"));
        _hint.AddToClassList("body-text--strong");
        schedule.Execute(KeepOnPage).Every(Kit.EachFrame);
        Close();
    }

    static VisualElement Part(VisualElement parent, string cls)
    {
        var part = new VisualElement { pickingMode = PickingMode.Ignore };
        part.AddToClassList(cls);
        parent.Add(part);
        return part;
    }

    static Label Line(string cls)
    {
        var line = new Label { pickingMode = PickingMode.Ignore };
        line.AddToClassList(cls);
        return line;
    }

    // nextIn: seconds to the next catch.
    public void Show(IReadOnlyList<Prize> held, int catches, int size, float nextIn, CardCollection cards)
    {
        _count.text = $"{catches}/{size}";
        EnableInClassList("bucket-tag--full", catches >= size);
        style.display = catches > 0 || IsOpen ? DisplayStyle.Flex : DisplayStyle.None;
        int wait = Mathf.CeilToInt(nextIn);
        _hint.text = catches > 0 ? L.Text(catches >= size ? "fish.full" : "fish.take") : L.Text("fish.empty", $"{wait / 60}:{wait % 60:00}");
        string now = string.Join(",", held.Select(p => $"{p.kind}{p.card}{p.chest}{p.amount}"));
        if (now == _shown) return;
        _shown = now;
        _row.Clear();
        foreach (var prize in held) _row.Add(RewardSlot.Of(prize, _config, cards: cards));
        _row.style.display = held.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
    }

    // Where each prize lies in the bubble, for it to fly from.
    public IEnumerable<Vector2> Places => _row.Children().Select(slot => slot.worldBound.center);

    public void Open()
    {
        IsOpen = true;
        style.display = DisplayStyle.Flex;
        _bubble.style.display = DisplayStyle.Flex;
        BringToFront();
    }

    public void Close()
    {
        IsOpen = false;
        _bubble.style.display = DisplayStyle.None;
    }

    // The bubble is wider than the label, which may stand at the page's edge.
    void KeepOnPage()
    {
        if (!IsOpen || parent == null) return;
        var page = parent.worldBound;
        float scale = page.width / parent.layout.width, middle = (worldBound.center.x - page.x) / scale, half = BubbleWidth * .5f + Edge;
        if (!float.IsFinite(middle)) return;
        float at = Mathf.Clamp(middle, half, Mathf.Max(half, parent.layout.width - half));
        _bubble.style.left = layout.width * .5f + at - middle - BubbleWidth * .5f - resolvedStyle.borderLeftWidth;
    }
}
