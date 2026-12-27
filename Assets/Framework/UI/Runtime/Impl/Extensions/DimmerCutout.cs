using UnityEngine;
using UnityEngine.UIElements;

namespace Core.UI
{
    public class DimmerCutout : VisualElement
    {
        public float MaxAlpha { get; set; } = 0.5f;
        private Color _dimColor = new(0f, 0f, 0f, 0.5f);
        private float _cornerRadius;

        private Rect _cutout;      // what can be touched through the dark
        private bool _hasCutout;
        private float _dark = 1f;  // how far the dark has come up, see CutAround

        public DimmerCutout()
        {
            generateVisualContent += OnGenerateVisualContent;
        }

        public void SetAlpha(float alpha)
        {
            _dimColor.a = alpha;
            MarkDirtyRepaint();
        }

        public void SetCutout(Rect rect, float cornerRadius = -1f)
        {
            if (cornerRadius < 0f) cornerRadius = _cornerRadius;
            // Asked every frame by what follows a button: the whole dark is drawn again only when the hole has moved.
            if (_hasCutout && _cutout == rect && Mathf.Approximately(_cornerRadius, cornerRadius) && _dark >= 1f) return;
            _cutout = rect;
            _cornerRadius = cornerRadius;
            _hasCutout = true;
            _dark = 1f;
            MarkDirtyRepaint();
        }

        // The dark comes up round the element, which stays lit where it stands: the hole never moves or changes size on its way.
        // Another one lit after it is so at once. ClearCutout begins again.
        private const float DarkenTime = 0.3f;
        private float _since = -1f;
        public bool Dark { get; private set; }

        // Asked every frame. Cut close round an element, following its own corners: a round button gets a round hole. The dark runs a hair
        // over its edge, or a bright line would show between the two. Returns the element's rect here.
        const float Overlap = 1f;
        public Rect CutAround(VisualElement target)
        {
            Rect local = this.WorldToLocal(target.worldBound);
            var drawn = Outline(target, target.worldBound);
            float scale = drawn?.layout.width > 0f ? this.WorldToLocal(drawn.worldBound).width / drawn.layout.width : 1f;
            float radius = drawn != null ? Mathf.Max(1f, drawn.resolvedStyle.borderTopRightRadius * scale - Overlap) : 12f;
            var close = new Rect(local.x + Overlap, local.y + Overlap, local.width - Overlap * 2f, local.height - Overlap * 2f);
            if (Dark)
            {
                SetCutout(close, radius);
                return local;
            }
            if (_since < 0f) _since = Time.unscaledTime;
            _dark = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - _since) / DarkenTime);
            Dark = _dark >= 1f;
            (_cutout, _cornerRadius, _hasCutout) = (close, radius, true);
            MarkDirtyRepaint();
            return local;
        }

        // What gives an element its rounded shape: itself, or the first part inside it that fills it and has round corners.
        static VisualElement Outline(VisualElement element, Rect whole)
        {
            Rect bound = element.worldBound;
            if (Mathf.Abs(bound.width - whole.width) > 1f || Mathf.Abs(bound.height - whole.height) > 1f) return null;
            if (element.resolvedStyle.borderTopRightRadius > 0f) return element;
            foreach (var part in element.Children())
                if (Outline(part, whole) is VisualElement found) return found;
            return null;
        }

        public void ClearCutout()
        {
            _hasCutout = Dark = false;
            _since = -1f;
            _dark = 1f;
            MarkDirtyRepaint();
        }

        public override bool ContainsPoint(Vector2 localPoint)
        {
            if (!_hasCutout) return base.ContainsPoint(localPoint);
            if (IsInsideRoundedRect(localPoint, _cutout, _cornerRadius)) return false;
            return base.ContainsPoint(localPoint);
        }

        private void OnGenerateVisualContent(MeshGenerationContext mgc)
        {
            var painter = mgc.painter2D;
            var size = contentRect;

            painter.fillColor = new Color(_dimColor.r, _dimColor.g, _dimColor.b, _dimColor.a * _dark);
            painter.BeginPath();

            painter.MoveTo(new Vector2(0, 0));
            painter.LineTo(new Vector2(size.width, 0));
            painter.LineTo(new Vector2(size.width, size.height));
            painter.LineTo(new Vector2(0, size.height));
            painter.ClosePath();

            if (_hasCutout)
            {
                AddRoundedRectReverse(painter, _cutout, _cornerRadius);
                painter.ClosePath();
            }

            painter.Fill(FillRule.OddEven);
        }

        private static void AddRoundedRectReverse(Painter2D painter, Rect rect, float radius)
        {
            var r = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * 0.5f);
            var x = rect.x;
            var y = rect.y;
            var w = rect.width;
            var h = rect.height;

            painter.MoveTo(new Vector2(x + r, y));
            painter.ArcTo(new Vector2(x, y), new Vector2(x, y + r), r);
            painter.LineTo(new Vector2(x, y + h - r));
            painter.ArcTo(new Vector2(x, y + h), new Vector2(x + r, y + h), r);
            painter.LineTo(new Vector2(x + w - r, y + h));
            painter.ArcTo(new Vector2(x + w, y + h), new Vector2(x + w, y + h - r), r);
            painter.LineTo(new Vector2(x + w, y + r));
            painter.ArcTo(new Vector2(x + w, y), new Vector2(x + w - r, y), r);
        }

        private static bool IsInsideRoundedRect(Vector2 point, Rect rect, float radius)
        {
            if (!rect.Contains(point)) return false;

            var r = Mathf.Min(radius, Mathf.Min(rect.width, rect.height) * 0.5f);

            var corners = new[]
            {
                new Vector2(rect.x + r, rect.y + r),
                new Vector2(rect.xMax - r, rect.y + r),
                new Vector2(rect.x + r, rect.yMax - r),
                new Vector2(rect.xMax - r, rect.yMax - r),
            };

            for (var i = 0; i < corners.Length; i++)
            {
                var cx = corners[i].x;
                var cy = corners[i].y;

                var inCornerX = (i % 2 == 0) ? point.x < cx : point.x > cx;
                var inCornerY = (i < 2) ? point.y < cy : point.y > cy;

                if (inCornerX && inCornerY)
                {
                    var dx = point.x - cx;
                    var dy = point.y - cy;
                    return dx * dx + dy * dy <= r * r;
                }
            }

            return true;
        }
    }
}
