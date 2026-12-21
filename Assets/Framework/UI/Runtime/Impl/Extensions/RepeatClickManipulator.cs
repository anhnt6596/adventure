using System;
using UnityEngine.UIElements;

namespace Core.UI
{
    public class RepeatClickManipulator : PointerManipulator
    {
        public string TriggerClass { get; set; } = "triggered-scale-in";
        private IVisualElementScheduledItem _triggerFxSchedule;

        private readonly Action _onClick;
        private readonly long _delayMs;
        private readonly long _intervalMs;

        private IVisualElementScheduledItem _schedule;
        private bool _pressing;
        public bool IsPressing => _pressing;
        private int _activePointerId = -1;

        /// <param name="onClick">Action to invoke immediately, then repeatedly while pressed.</param>
        /// <param name="delayMs">Delay before repeat starts.</param>
        /// <param name="intervalMs">Interval between repeats.</param>
        public RepeatClickManipulator(Action onClick, long delayMs = 400, long intervalMs = 80)
        {
            _onClick = onClick ?? throw new ArgumentNullException(nameof(onClick));
            _delayMs = delayMs;
            _intervalMs = intervalMs;
        }

        protected override void RegisterCallbacksOnTarget()
        {
            if (target is Button btn) btn.clickable = null;  
            target.AddToClassList("repeat-button");
            target.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerCancelEvent>(OnPointerCancel, TrickleDown.TrickleDown);
            target.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            target.RegisterCallback<DetachFromPanelEvent>(OnDetach);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.RemoveFromClassList("repeat-button");
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerCancelEvent>(OnPointerCancel, TrickleDown.TrickleDown);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<DetachFromPanelEvent>(OnDetach);

            Cancel();
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (_pressing || !target.enabledInHierarchy)
                return;

            if (evt.button != 0)
                return;

            // Prevent duplicate/reentrant scheduling.
            Cancel();

            _pressing = true;
            _activePointerId = evt.pointerId;

            target.CapturePointer(_activePointerId);

            Trigger();
            evt.StopPropagation();
            if (!_pressing) return;

            _schedule = target.schedule
                .Execute(() =>
                {
                    if (_pressing) Trigger();
                })
                .StartingIn(_delayMs)
                .Every(_intervalMs);

        }

        private void Trigger()
        {
            _onClick?.Invoke();
            if (_pressing) PlayTriggerEffect();
        }
        private void PlayTriggerEffect()
        {
            target.RemoveFromClassList(TriggerClass);
            _triggerFxSchedule?.Pause();

            target.AddToClassList(TriggerClass);

            _triggerFxSchedule = target.schedule.Execute(() =>
            {
                target.RemoveFromClassList(TriggerClass);
            }).StartingIn(70);
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (evt.pointerId != _activePointerId)
                return;

            Cancel();
        }

        private void OnPointerCancel(PointerCancelEvent evt)
        {
            if (evt.pointerId != _activePointerId)
                return;

            Cancel();
        }

        private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
        {
            if (evt.pointerId == _activePointerId) Cancel();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (evt.pointerId == _activePointerId && !target.worldBound.Contains(evt.position)) Cancel();
        }

        private void OnDetach(DetachFromPanelEvent evt) => Cancel();

        public void Cancel()
        {
            _pressing = false;
            _triggerFxSchedule?.Pause();
            target?.RemoveFromClassList(TriggerClass);

            _schedule?.Pause();
            _schedule = null;

            int pointer = _activePointerId;
            _activePointerId = -1;
            if (target != null && pointer != -1 && target.HasPointerCapture(pointer))
                target.ReleasePointer(pointer);
        }
    }
}
