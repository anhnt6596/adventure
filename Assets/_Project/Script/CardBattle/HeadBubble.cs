using System;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// A small bubble with a mark in it ("!"), or a few words (words), over a head on the field: it pops up, stays on the head as it or the camera
// moves, time standing still or not, and goes when disposed.
public sealed class HeadBubble : IDisposable
{
    readonly VisualElement _bubble;

    // top: the top of the head in the world; null once there is no head, and the bubble hides.
    // place: where on root a point of the world is seen, for a view that is not the screen itself.
    public HeadBubble(VisualElement root, Camera view, Func<Vector3?> top, string mark, bool words = false,
                      Func<Vector3, Vector2> place = null)
    {
        _bubble = new VisualElement { pickingMode = PickingMode.Ignore };
        _bubble.styleSheets.Add(Kit.Style("Dialogue"));
        _bubble.AddToClassList("kit");   // the game's font
        _bubble.AddToClassList("head-bubble");
        _bubble.EnableInClassList("head-bubble--words", words);
        _bubble.AddToClassList("head-bubble--away");
        var tail = new VisualElement { pickingMode = PickingMode.Ignore };
        tail.AddToClassList("opening-card__tail");
        _bubble.Add(tail);
        var label = new Label(mark) { pickingMode = PickingMode.Ignore };
        label.AddToClassList("head-bubble__mark");
        _bubble.Add(label);
        root.Add(_bubble);
        _bubble.schedule.Execute(() =>
        {
            var at = view != null ? top() : null;
            _bubble.style.display = at.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (!at.HasValue) return;
            if (root.IndexOf(_bubble) != root.childCount - 1) _bubble.BringToFront();   // over the dark of a dialogue
            Vector2 on = place != null ? place(at.Value) : root.WorldToLocal(RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, at.Value, view));
            _bubble.style.left = on.x;
            _bubble.style.top = on.y;
            _bubble.RemoveFromClassList("head-bubble--away");
        }).Every(0);
    }

    public void Dispose() => _bubble.RemoveFromHierarchy();
}
