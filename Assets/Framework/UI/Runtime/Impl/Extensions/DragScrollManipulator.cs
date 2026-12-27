using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Core.UI
{
    // Moves a ScrollView the way a phone's lists move, for finger and mouse alike: the content stays under the pointer,
    // runs on when let go, stretches past its ends and springs back, and eases along with the mouse wheel. Added to the
    // ScrollView itself. It takes over from Unity's own touch scrolling, which would run at the same time.
    public class DragScrollManipulator : PointerManipulator
    {
        const float DragThreshold = 14f;     // px along the list before a press is a drag and no longer a tap
        const float SpeedWindow = 0.08f;     // seconds of the drag its speed is taken from
        const float HeldStill = 0.06f;       // a pointer still for this long before it lets go throws nothing
        const float GlideTime = 0.325f;      // seconds in which a glide loses about two thirds of its speed
        const float MaxSpeed = 7000f;        // px a second
        const float CatchSpeed = 150f;       // a press on a list faster than this only stops it
        const float Spring = 14f;            // stiffness of the pull back to an end
        const float Stretch = 0.55f;         // how readily the list stretches past an end
        const float WheelStep = 160f;        // px a wheel notch
        const float EaseRate = 16f;          // how fast it follows the wheel, per second

        enum Motion { None, Glide, Ease }

        readonly List<(float time, Vector2 at)> _trail = new List<(float, Vector2)>();
        bool _tracking, _dragging;
        int _pointer;
        Vector2 _grab, _grabAt;              // where the pointer took hold, and where the list was then
        Vector2 _at, _speed, _easeTo, _shown;
        Motion _motion;
        float _lastStep;
        IVisualElementScheduledItem _step;

        public bool IsDragging => _dragging;
        // While set, moving the pointer does not scroll: something else inside has taken the drag.
        public bool Suspended { get; set; }

        ScrollView View => (ScrollView)target;

        public DragScrollManipulator() => activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });

        protected override void RegisterCallbacksOnTarget()
        {
            View.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            target.RegisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
            target.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerMoveEvent>(OnMove, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerUpEvent>(OnUp, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerCancelEvent>(OnCancel, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
            target.UnregisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
            Rest();
        }

        // Something else inside takes the finger: the list stops where it is and moves no more until the next press.
        public void LetGo()
        {
            Release(false);
            _speed = Vector2.zero;
        }

        // Eases the list to an offset.
        public void EaseTo(Vector2 offset)
        {
            Take();
            _easeTo = Vector2.Min(Vector2.Max(offset, Vector2.zero), Limit);
            Run(Motion.Ease);
        }

        void OnDown(PointerDownEvent e)
        {
            if (_tracking || !CanStartManipulation(e)) return;
            bool caught = _motion == Motion.Glide && _speed.magnitude > CatchSpeed;
            Take();
            if (Limit == Vector2.zero) return;
            _tracking = true;
            _pointer = e.pointerId;
            Hold(View.WorldToLocal(e.position));
            if (!caught) return;
            Drag();
            e.StopPropagation();   // what lies under the finger was not aimed at
        }

        void OnMove(PointerMoveEvent e)
        {
            if (!_tracking || e.pointerId != _pointer) return;
            if (e.pointerType != UnityEngine.UIElements.PointerType.mouse || _dragging) e.StopPropagation();
            if (Suspended) return;
            if (e.pressedButtons == 0) { Release(false); return; }

            Vector2 at = View.WorldToLocal(e.position);
            if (!_dragging)
            {
                var way = Along(at - _grab);
                if (way.magnitude < DragThreshold) return;
                Hold(at);   // from here, so the list does not jump by the threshold
                Drag();
                e.StopPropagation();
            }
            float now = Time.realtimeSinceStartup;
            _trail.Add((now, at));
            while (_trail.Count > 2 && now - _trail[0].time > SpeedWindow) _trail.RemoveAt(0);
            _at = _grabAt - Along(at - _grab);
            Show(Stretched(_at));
        }

        void OnUp(PointerUpEvent e)
        {
            if (!_tracking || e.pointerId != _pointer) return;
            if (_dragging) e.StopPropagation();
            Release(!Suspended);
        }

        void OnCancel(PointerCancelEvent e)
        {
            if (_tracking && e.pointerId == _pointer) Release(false);
        }

        // Also heard when a button inside loses the pointer to this drag: only the list's own loss ends it.
        void OnCaptureOut(PointerCaptureOutEvent e)
        {
            if (e.target == target && _dragging) Release(false);
        }

        void OnWheel(WheelEvent e)
        {
            var limit = Limit;
            if (limit == Vector2.zero || _dragging) return;
            e.StopPropagation();
            var notch = new Vector2(Mathf.Clamp(e.delta.x, -1f, 1f), Mathf.Clamp(e.delta.y, -1f, 1f));
            if (limit.y <= 0f && notch.x == 0f) notch = new Vector2(notch.y, 0f);   // a sideways list turns with the plain wheel
            var from = _motion == Motion.Ease ? _easeTo : View.scrollOffset;
            EaseTo(from + notch * WheelStep);
        }

        void Hold(Vector2 at)
        {
            _grab = at;
            _grabAt = _at;
            _trail.Clear();
            _trail.Add((Time.realtimeSinceStartup, at));
        }

        void Drag()
        {
            _dragging = true;
            target.CapturePointer(_pointer);
        }

        void Release(bool thrown)
        {
            bool dragged = _dragging;
            _tracking = _dragging = false;
            if (target.HasPointerCapture(_pointer)) target.ReleasePointer(_pointer);
            if (!dragged) return;
            _at = Stretched(_at);
            _speed = Vector2.zero;
            var (time, at) = _trail[_trail.Count - 1];
            if (thrown && _trail.Count > 1 && Time.realtimeSinceStartup - time < HeldStill)
                _speed = Vector2.ClampMagnitude(-Along(at - _trail[0].at) / Mathf.Max(0.008f, time - _trail[0].time), MaxSpeed);
            Run(Motion.Glide);
        }

        // The list as it stands now is where the next movement starts.
        void Take()
        {
            var stretch = _motion == Motion.None ? Vector2.zero : _at - Clamped(_at);
            Rest();
            _at = View.scrollOffset + stretch;
        }

        void Rest()
        {
            _motion = Motion.None;
            _step?.Pause();
        }

        void Run(Motion motion)
        {
            _motion = motion;
            _shown = View.scrollOffset;
            _lastStep = Time.realtimeSinceStartup;
            if (_step == null) _step = target.schedule.Execute(Step).Every(1);   // once a frame
            else _step.Resume();
        }

        void Step()
        {
            float now = Time.realtimeSinceStartup;
            float dt = Mathf.Min(now - _lastStep, 0.05f);
            _lastStep = now;
            if (_motion == Motion.None || dt <= 0f) return;
            // Something else moved the list, or its content changed: that stands.
            if ((View.scrollOffset - _shown).sqrMagnitude > 4f) { Rest(); return; }

            bool done;
            if (_motion == Motion.Ease)
            {
                _at = Vector2.Lerp(_at, _easeTo, 1f - Mathf.Exp(-EaseRate * dt));
                done = (_at - _easeTo).sqrMagnitude < 0.25f;
                if (done) _at = _easeTo;
            }
            else
            {
                var limit = Limit;
                bool x = Glide(ref _at.x, ref _speed.x, limit.x, dt), y = Glide(ref _at.y, ref _speed.y, limit.y, dt);
                done = x && y;
            }
            Show(_at);
            if (done) Rest();
        }

        // One direction for one frame; true once at rest.
        static bool Glide(ref float at, ref float speed, float limit, float dt)
        {
            float past = at - Mathf.Clamp(at, 0f, limit);
            if (past == 0f)
            {
                at += speed * dt;
                speed *= Mathf.Exp(-dt / GlideTime);
                if (Mathf.Abs(speed) >= 12f) return false;
                speed = 0f;
                return at >= 0f && at <= limit;
            }
            // Critically damped: back to the end without swinging through it.
            float end = at - past, pull = speed + Spring * past, fade = Mathf.Exp(-Spring * dt);
            at = end + (past + pull * dt) * fade;
            speed = (speed - Spring * pull * dt) * fade;
            if (Mathf.Abs(at - end) > 0.5f || Mathf.Abs(speed) > 12f) return false;
            at = end;
            speed = 0f;
            return true;
        }

        Vector2 Limit
        {
            get
            {
                float High(Scroller s) => float.IsNaN(s.highValue) || s.highValue > 1e6f ? 0f : Mathf.Max(0f, s.highValue);
                var mode = View.mode;
                return new Vector2(mode == ScrollViewMode.Vertical ? 0f : High(View.horizontalScroller),
                    mode == ScrollViewMode.Horizontal ? 0f : High(View.verticalScroller));
            }
        }

        // Only the directions the list can go.
        Vector2 Along(Vector2 v)
        {
            var limit = Limit;
            return new Vector2(limit.x > 0f ? v.x : 0f, limit.y > 0f ? v.y : 0f);
        }

        Vector2 Clamped(Vector2 at) => Vector2.Min(Vector2.Max(at, Vector2.zero), Limit);

        // Past an end the list follows less and less.
        Vector2 Stretched(Vector2 at)
        {
            var end = Clamped(at);
            var size = View.contentViewport.layout.size;
            static float Give(float past, float room) =>
                room <= 0f ? 0f : Mathf.Sign(past) * room * (1f - 1f / (Mathf.Abs(past) * Stretch / room + 1f));
            return end + new Vector2(Give(at.x - end.x, size.x), Give(at.y - end.y, size.y));
        }

        void Show(Vector2 at)
        {
            var end = Clamped(at);
            View.scrollOffset = _shown = end;
            // The ScrollView stops at its ends and at whole pixels; its content is moved the rest here.
            View.contentContainer.style.translate = new Translate(-at.x, -at.y);
        }
    }
}
