using System;
using Core.UI;
using UnityEngine;
using UnityEngine.UIElements;

// Cards on the Cards page picked up and moved. A press held still for a moment lifts the card: a copy of it follows
// the pointer, the card itself fades, and letting go drops it there, the page deciding what that means. A press that
// moves first is the page's scrolling, and a tap, quick or held, that never carries the card anywhere is still a tap.
public sealed class DeckDrag
{
    const long HoldMs = 200;
    const float GhostScale = 1.1f;
    const float CarryDistance = 12f;   // how far a lifted card must go before letting it go is a drop, not a tap

    readonly VisualElement _root;
    readonly DragScrollManipulator _scroll;
    VisualElement _view, _face, _ghost;
    Action<Vector2> _moved, _dropped;
    int _pointer = -1, _pressed = -1;
    bool _swallowClick, _carried;
    Vector2 _liftedAt;

    public DeckDrag(VisualElement root, DragScrollManipulator scroll)
    {
        _root = root;
        _scroll = scroll;
        // On the way down from the root: the list keeps a finger's moves from what is inside it.
        root.RegisterCallback<PointerMoveEvent>(e =>
        {
            if (!Lifted || e.pointerId != _pointer) return;
            Place(e.position);
            if (!_carried && ((Vector2)e.position - _liftedAt).magnitude >= CarryDistance) _carried = true;
            _moved(e.position);
        }, TrickleDown.TrickleDown);
    }

    public bool Lifted => _view != null;

    // view: what takes the press; face: the card drawn on it; ghost: makes the copy that follows the pointer.
    // moved: the pointer's place while carried; dropped: where it was let go.
    public void Add(VisualElement view, VisualElement face, Func<VisualElement> ghost, Action<Vector2> moved,
                    Action<Vector2> dropped)
    {
        view.RegisterCallback<PointerDownEvent>(e =>
        {
            if (e.button != 0 || Lifted) return;
            _pressed = e.pointerId;
            int id = e.pointerId;
            Vector2 at = e.position;
            view.schedule.Execute(() =>
            {
                if (_pressed != id || _scroll.IsDragging || Lifted || view.panel == null) return;
                Lift(view, face, ghost(), moved, dropped, id, at);
            }).StartingIn(HoldMs);
        });
        view.RegisterCallback<PointerUpEvent>(e =>
        {
            if (e.pointerId == _pressed) _pressed = -1;
            if (_view != view || e.pointerId != _pointer) return;
            var dropped = _dropped;
            bool carried = _carried;
            Drop();
            if (!carried) return;
            _swallowClick = true;
            dropped(e.position);
        });
        view.RegisterCallback<PointerCaptureOutEvent>(_ => { if (_view == view) Drop(); });
        // The tap that ends a drag is not a tap on the card.
        view.RegisterCallback<ClickEvent>(e =>
        {
            if (!_swallowClick) return;
            _swallowClick = false;
            e.StopImmediatePropagation();
        }, TrickleDown.TrickleDown);
    }

    void Lift(VisualElement view, VisualElement face, VisualElement ghost, Action<Vector2> moved, Action<Vector2> dropped,
              int pointer, Vector2 at)
    {
        _view = view;
        _face = face;
        _moved = moved;
        _dropped = dropped;
        _pointer = pointer;
        _swallowClick = false;
        _carried = false;
        _liftedAt = at;
        _scroll.Suspended = true;
        view.CapturePointer(pointer);

        _ghost = ghost;
        IgnorePicking(_ghost);
        _ghost.style.position = Position.Absolute;
        _ghost.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
        _ghost.style.scale = new Scale(new Vector3(GhostScale, GhostScale, 1f));
        _root.Add(_ghost);
        _face.style.opacity = 0.35f;
        Place(at);
        _moved(at);
    }

    void Drop()
    {
        if (_view == null) return;
        // Cleared before letting the pointer go: releasing it raises PointerCaptureOut, which comes back here.
        var view = _view;
        int pointer = _pointer;
        _ghost?.RemoveFromHierarchy();
        _face.style.opacity = StyleKeyword.Null;
        _scroll.Suspended = false;
        _view = _face = _ghost = null;
        _pointer = -1;
        if (view.HasPointerCapture(pointer)) view.ReleasePointer(pointer);
    }

    void Place(Vector2 at)
    {
        Vector2 local = _root.WorldToLocal(at);
        _ghost.style.left = local.x;
        _ghost.style.top = local.y;
    }

    static void IgnorePicking(VisualElement e)
    {
        e.pickingMode = PickingMode.Ignore;
        foreach (var child in e.Children()) IgnorePicking(child);
    }
}
