using UnityEngine;
using UnityEngine.UIElements;

namespace Core.UI
{
    // Scrolls a ScrollView by dragging, like a finger swipe: let go while moving and it glides on, slowing down.
    public class DragScrollManipulator : PointerManipulator
    {
        private const float DragThreshold = 5f;
        private const float GlideDecay = 0.94f;        // velocity kept per 16 ms of glide
        private const float GlideStop = 0.02f;         // px per ms below which the glide ends
        private const long GlideTick = 16;

        private ScrollView _scrollView;
        private bool _isTracking;
        private bool _isDragging;
        private int _trackingPointerId;
        private Vector2 _startPointer;
        private Vector2 _startOffset;
        private Vector2 _lastPointer;
        private float _lastTime;
        private Vector2 _velocity;                     // px per ms, in scroll-offset space
        private IVisualElementScheduledItem _glide;

        public bool IsDragging => _isDragging;
        // While set, moving the pointer does not scroll: something else inside has taken the drag.
        public bool Suspended { get; set; }

        public DragScrollManipulator(ScrollView scrollView)
        {
            _scrollView = scrollView;
            activators.Add(new ManipulatorActivationFilter { button = MouseButton.LeftMouse });
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
            _glide?.Pause();
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (!CanStartManipulation(evt)) return;

            _glide?.Pause();
            _isTracking = true;
            _isDragging = false;
            _trackingPointerId = evt.pointerId;
            _startPointer = _lastPointer = evt.position;
            _lastTime = Time.realtimeSinceStartup;
            _startOffset = _scrollView.scrollOffset;
            _velocity = Vector2.zero;
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (!_isTracking || evt.pointerId != _trackingPointerId || Suspended) return;

            var delta = (Vector2)evt.position - _startPointer;

            if (!_isDragging)
            {
                if (delta.magnitude < DragThreshold) return;

                _isDragging = true;
                target.CapturePointer(evt.pointerId);
            }

            float now = Time.realtimeSinceStartup;
            float ms = Mathf.Max(1f, (now - _lastTime) * 1000f);
            _velocity = (_lastPointer - (Vector2)evt.position) / ms;
            _lastPointer = evt.position;
            _lastTime = now;

            _scrollView.scrollOffset = _startOffset - delta;
            evt.StopPropagation();
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (!_isTracking || evt.pointerId != _trackingPointerId) return;

            var wasDragging = _isDragging;
            _isTracking = false;
            _isDragging = false;

            if (wasDragging)
            {
                target.ReleasePointer(evt.pointerId);
                evt.StopPropagation();
                // A pointer held still before letting go has no speed left to carry.
                if (!Suspended && Time.realtimeSinceStartup - _lastTime < 0.1f) Glide();
            }
        }

        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            _isTracking = false;
            _isDragging = false;
        }

        private void Glide()
        {
            if (_velocity.magnitude < GlideStop) return;
            if (_glide == null) _glide = target.schedule.Execute(GlideStep).Every(GlideTick);
            else _glide.Resume();
        }

        private void GlideStep(TimerState t)
        {
            float ms = Mathf.Max(1f, t.deltaTime);
            var before = _scrollView.scrollOffset;
            _scrollView.scrollOffset = before + _velocity * ms;
            _velocity *= Mathf.Pow(GlideDecay, ms / GlideTick);
            // Stopped by an edge of the content, or slowed to nothing.
            if (_velocity.magnitude < GlideStop || _scrollView.scrollOffset == before) _glide.Pause();
        }
    }
}
