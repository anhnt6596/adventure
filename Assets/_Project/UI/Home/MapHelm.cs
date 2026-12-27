using System;
using UnityEngine;
using UnityEngine.UIElements;

// The map's wheel with the scene behind it: one turns the other, as if the ship turned. The wheel is turned by a tap on a level, which
// brings it to the top, or by hand, held anywhere from the boss's edge out to the handles' ends; let go, the nearest level comes to the top.
public sealed class MapHelm : VisualElement
{
    const float Room = 940f;                       // what the wheel takes across at full size
    const float Near = 142f, Far = 456f;           // the band one can hold
    const float Tap = 12f;                         // how far a finger goes before it is no longer a tap
    const float SnapTime = .26f, NotchTime = .045f, Past = 1.1f;

    public readonly ShipWheel Wheel;
    public readonly MapScene Scene = new MapScene();

    readonly VisualElement _board = new VisualElement { pickingMode = PickingMode.Ignore };
    readonly int _ring;
    float _scale = 1f;
    IVisualElementScheduledItem _turning;
    int _pointer = -1;
    Vector2 _pressed;
    float _angle;
    bool _steered;   // the end of a turn by hand is not a tap

    // A level tapped, by its place in the chapter, where it stands now.
    public event Action<int> Tapped;

    // Set, no hand can turn it.
    public bool Locked;

    public MapHelm(int levels)
    {
        _ring = levels - 1;
        AddToClassList("map__sea");
        Add(Scene);
        _board.AddToClassList("map__board");
        Add(_board);
        Wheel = new ShipWheel(levels);
        Wheel.Tapped += place => { if (!_steered) Tapped?.Invoke(place); };
        _board.Add(Wheel);
        Scene.Lit += Wheel.Tint;
        RegisterCallback<GeometryChangedEvent>(e =>
        {
            // On a narrow screen the wheel shrinks, never the scene.
            _scale = Mathf.Min(1f, e.newRect.width / Room);
            _board.style.scale = new Scale(new Vector3(_scale, _scale, 1f));
            Scene.WheelScale = _scale;
        });
        RegisterCallback<PointerDownEvent>(Hold, TrickleDown.TrickleDown);
        RegisterCallback<PointerMoveEvent>(Steer);
        RegisterCallback<PointerUpEvent>(e => LetGo(e.pointerId));
        RegisterCallback<PointerCancelEvent>(e => LetGo(e.pointerId));
        RegisterCallback<PointerCaptureOutEvent>(e => LetGo(e.pointerId));
        RegisterCallback<DetachFromPanelEvent>(_ => Rest());
    }

    // Another chapter on the wheel: it stands with this level at the top at once, and the scene goes on as it was.
    public void Set(float top)
    {
        Stop();
        Wheel.Top = top;
    }

    // Turned, and the ship with it.
    void Turn(float top)
    {
        Scene.About += top - Wheel.Top;
        Wheel.Top = top;
    }

    void Stop()
    {
        _turning?.Pause();
        _turning = null;
    }

    // Left in the middle of a turn, it is found standing on a level.
    void Rest()
    {
        Stop();
        _pointer = -1;
        Wheel.Top = Mathf.Round(Wheel.Top);
    }

    // Brings a level to the top the short way round, and tells as soon as it is there: the wheel still has to come back from a little
    // past it. The boss is in the middle: nothing to turn.
    const float There = .5f;   // of the turn's time
    public void Bring(int place, Action there)
    {
        float way = place >= _ring ? 0f : Mathf.Repeat(place - Wheel.Top + _ring * .5f, _ring) - _ring * .5f;
        if (Mathf.Abs(way) < .01f)
        {
            Stop();
            there?.Invoke();
            return;
        }
        bool told = false;
        TurnTo(Wheel.Top + way, SnapTime + NotchTime * Mathf.Abs(way), Past, k =>
        {
            if (told || k < There) return;
            told = true;
            there?.Invoke();
        });
    }

    // past: how far it goes beyond, before it comes back. on: how far along it is, 0 to 1. A newer turn, or a hand, ends it without a word.
    public void TurnTo(float to, float seconds, float past, Action<float> on = null)
    {
        Stop();
        float from = Wheel.Top, start = Time.unscaledTime;
        IVisualElementScheduledItem mine = null;
        void Step()
        {
            float k = Mathf.Clamp01((Time.unscaledTime - start) / seconds), p = k - 1f;
            Turn(from + (to - from) * (1f + (past + 1f) * p * p * p + past * p * p));
            on?.Invoke(k);
            if (k >= 1f && _turning == mine) Stop();
        }
        _turning = mine = schedule.Execute(Step).Every(Kit.EachFrame);
    }

    // ---- by hand ----

    Vector2 FromMiddle(Vector2 at) => (at - contentRect.size * .5f) / _scale;
    float AngleAt(Vector2 at) => Mathf.Atan2(at.y, at.x) * Mathf.Rad2Deg * _ring / 360f;   // in notches

    void Hold(PointerDownEvent e)
    {
        _steered = false;
        if (_pointer >= 0 && e.pointerId != _pointer || Locked || e.button != 0) return;
        Vector2 at = this.WorldToLocal((Vector2)e.position), from = FromMiddle(at);
        if (from.magnitude < Near || from.magnitude > Far) return;
        _pointer = e.pointerId;
        _pressed = at;
        _angle = AngleAt(from);
    }

    void Steer(PointerMoveEvent e)
    {
        if (e.pointerId != _pointer) return;
        Vector2 at = this.WorldToLocal((Vector2)e.position);
        if (!_steered)
        {
            if ((at - _pressed).magnitude < Tap) return;
            _steered = true;
            Stop();
            this.CapturePointer(_pointer);
            _angle = AngleAt(FromMiddle(at));
            return;
        }
        float now = AngleAt(FromMiddle(at)), step = Mathf.Repeat(now - _angle + _ring * .5f, _ring) - _ring * .5f;   // over the seam at half a turn
        _angle = now;
        Turn(Wheel.Top - step);
    }

    void LetGo(int pointer)
    {
        if (pointer != _pointer) return;
        _pointer = -1;
        if (this.HasPointerCapture(pointer)) this.ReleasePointer(pointer);
        if (_steered && panel != null) TurnTo(Mathf.Round(Wheel.Top), SnapTime, Past);
    }
}
