using System;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;
using static Core.UI.VisualElementExtensions;

namespace Core.UI
{
    public abstract class BaseTooltip : UIView, ITooltip
    {
        public override UILayer DefaultLayer { get; } = UILayer.Overlay;

        protected virtual bool DismissOnTapOutside => true;

        // Between it and what it is over: the room its arrow stands in.
        protected virtual float Gap => 8f;

        private Func<Rect> _anchor;
        private TooltipAnchor _preferred;

        private VisualElement _body;
        private VisualElement _arrow;
        private ValueAnimation<float> _anim;
        private IVisualElementScheduledItem _autoHideSchedule;

        public BaseTooltip(VisualElement root) : base(root)
        {
            root.pickingMode = PickingMode.Ignore;
            _body = root.Q<VisualElement>("tooltip-body");
            _arrow = root.Q<VisualElement>("tooltip-arrow");
            _body.RegisterCallback<GeometryChangedEvent>(_ => Place());
        }

        public void SetAnchor(VisualElement anchor, TooltipAnchor position = TooltipAnchor.Auto)
        {
            Anchor(() => anchor.worldBound, position);
        }

        public void SetAnchor(float x, float y, TooltipAnchor position = TooltipAnchor.Auto)
        {
            Anchor(() => new Rect(x, y, 0, 0), position);
        }

        // Placed as soon as its size is known, and again when that changes. The same size as last time tells of no change,
        // so it is placed once more by itself.
        private void Anchor(Func<Rect> anchor, TooltipAnchor position)
        {
            _anchor = anchor;
            _preferred = position;
            _body.schedule.Execute(Place);
        }

        private void Place()
        {
            if (_anchor == null || Root.parent == null || !(_body.resolvedStyle.width > 0f)) return;
            ApplyPosition(_anchor(), _preferred);
        }

        private void ApplyPosition(Rect anchorBound, TooltipAnchor preferred)
        {
            var tooltipSize = new Vector2(_body.resolvedStyle.width, _body.resolvedStyle.height);
            var containerBound = Root.parent.worldBound;
            var parentOffset = Root.parent.worldBound.position;

            var (pos, resolved) = TooltipPositioner.Calculate(
                anchorBound, tooltipSize, containerBound, preferred, Gap);

            _body.style.position = Position.Absolute;
            _body.style.left = pos.x - parentOffset.x;
            _body.style.top = pos.y - parentOffset.y;

            // Body and arrow grow as one, out of the spot on the anchor's edge that the arrow points at.
            var tip = resolved switch
            {
                TooltipAnchor.Above => new Vector2(anchorBound.center.x, anchorBound.yMin),
                TooltipAnchor.Below => new Vector2(anchorBound.center.x, anchorBound.yMax),
                TooltipAnchor.Left => new Vector2(anchorBound.xMin, anchorBound.center.y),
                TooltipAnchor.Right => new Vector2(anchorBound.xMax, anchorBound.center.y),
                _ => anchorBound.center,
            } - parentOffset;
            Root.style.transformOrigin = new TransformOrigin(
                new Length(tip.x, LengthUnit.Pixel),
                new Length(tip.y, LengthUnit.Pixel));

            ApplyArrow(anchorBound, pos, tooltipSize, parentOffset, resolved);
        }

        private void ApplyArrow(Rect anchorBound, Vector2 bodyPos, Vector2 bodySize, Vector2 parentOffset, TooltipAnchor resolved)
        {
            if (_arrow == null) return;

            var arrowW = _arrow.resolvedStyle.width;
            var arrowH = _arrow.resolvedStyle.height;
            float arrowX, arrowY;
            float rotation;

            switch (resolved)
            {
                case TooltipAnchor.Above:
                    arrowX = anchorBound.center.x - arrowW / 2f;
                    arrowY = bodyPos.y + bodySize.y;
                    rotation = 180f;
                    break;
                case TooltipAnchor.Below:
                    arrowX = anchorBound.center.x - arrowW / 2f;
                    arrowY = bodyPos.y - arrowH;
                    rotation = 0f;
                    break;
                case TooltipAnchor.Left:
                    arrowX = bodyPos.x + bodySize.x;
                    arrowY = anchorBound.center.y - arrowH / 2f;
                    rotation = 270f;
                    break;
                case TooltipAnchor.Right:
                    arrowX = bodyPos.x - arrowW;
                    arrowY = anchorBound.center.y - arrowH / 2f;
                    rotation = 90f;
                    break;
                default:
                    return;
            }

            _arrow.style.position = Position.Absolute;
            _arrow.style.left = arrowX - parentOffset.x;
            _arrow.style.top = arrowY - parentOffset.y;
            _arrow.style.rotate = new Rotate(rotation);
        }

        public override void OnShow()
        {
            _isClosing = false;
            Clear(ref _autoHideSchedule);
            base.OnShow();
            DOShowFx();

            if (DismissOnTapOutside)
            {
                _uiSystem.OnScreenTapped += OnScreenTap;
            }
        }

        public override void OnHide()
        {
            _isClosing = false;
            _uiSystem.OnScreenTapped -= OnScreenTap;
            _anim?.Stop();
            _anim = null;
            base.OnHide();
        }

        private void OnScreenTap(Vector2 panelPos)
        {
            var localPos = _body.WorldToLocal(panelPos);
            if (_body.ContainsPoint(localPos)) return;

            Close();
        }

        public void AutoHideIn(float seconds)
        {
            Clear(ref _autoHideSchedule);
            _autoHideSchedule = Root.schedule.Execute(Close)
                .StartingIn((long)(seconds * 1000f));
        }

        private bool _isClosing;

        public void Close()
        {
            if (_isClosing) return;
            _isClosing = true;
            Clear(ref _autoHideSchedule);
            DOHideFx();
        }

        private void DOShowFx()
        {
            _anim?.Stop();

            Root.style.scale = new Scale(Vector3.zero);

            _anim = Root.experimental.animation
                .Start(0f, 1f, 250, (e, v) => e.style.scale = new Scale(new Vector3(v, v, 1)))
                .Ease(Easing.OutBack)
                .KeepAlive()
                .OnCompleted(() => _anim = null);
        }

        private void DOHideFx()
        {
            _anim?.Stop();

            _anim = Root.experimental.animation
                .Start(1f, 0f, 150, (e, v) => e.style.scale = new Scale(new Vector3(v, v, 1)))
                .Ease(Easing.InSine)
                .KeepAlive()
                .OnCompleted(() => { _anim = null; _uiSystem.Hide(this); });
        }
    }
}
