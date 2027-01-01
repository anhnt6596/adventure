using UnityEngine;
using UnityEngine.UIElements;

namespace Core.UI
{
    // A dark sheet with one element lit. A live picture of the element lies on the dark (ElementMirror), so its corners, words and
    // badge are always whole; the element itself stays where it is and takes the touches. As the dark comes, a soft-edged
    // round opening closes in from the whole screen onto the element until nothing of it is left, and leads the eye there.
    public class DimmerCutout : VisualElement
    {
        const float CloseTime = 0.3f;
        const float Feather = 1200f;   // the opening's soft edge, as thick all the way until only the edge is left
        const int Around = 64, FadeSteps = 8;

        readonly ElementMirror _mirror = new();
        float _alpha = 0.5f;
        Rect _lit;             // where the element is; touches go through there
        bool _hasCutout;
        float _since = -1f;
        float _closed;         // 0 the opening is as wide as the screen, 1 shut

        // The opening has shut: all is dark but the element. Another one lit after it is so at once; ClearCutout begins again.
        public bool Dark { get; private set; }

        // Whether the opening is still to close in: once, the first time something is lit. After that, or set false, it is dark at once.
        public bool CloseIn { get; set; } = true;

        public DimmerCutout()
        {
            generateVisualContent += Draw;
            Add(_mirror);
        }

        public void SetAlpha(float alpha)
        {
            _alpha = alpha;
            MarkDirtyRepaint();
        }

        // Asked every frame. Returns the element's rect here.
        public Rect CutAround(VisualElement target)
        {
            Rect local = this.WorldToLocal(target.worldBound);
            _mirror.Follow(target);
            _lit = local;
            _hasCutout = true;
            if (!Dark)
            {
                if (_since < 0f) _since = Time.unscaledTime;
                _closed = CloseIn ? Mathf.Clamp01((Time.unscaledTime - _since) / CloseTime) : 1f;
                Dark = _closed >= 1f;
                if (Dark) CloseIn = false;
                MarkDirtyRepaint();
            }
            return local;
        }

        public void ClearCutout()
        {
            if (!_hasCutout) return;
            _hasCutout = Dark = false;
            _since = -1f;
            _mirror.Drop();
            MarkDirtyRepaint();
        }

        public override bool ContainsPoint(Vector2 localPoint) =>
            !(_hasCutout && _lit.Contains(localPoint)) && base.ContainsPoint(localPoint);

        // Rings round the element's middle, each further out and darker, the last beyond the screen.
        void Draw(MeshGenerationContext context)
        {
            Rect all = contentRect;
            if (!(all.width > 0f) || !(all.height > 0f)) return;
            if (!_hasCutout || Dark)
            {
                var sheet = context.Allocate(4, 6);
                Put(sheet, new Vector2(all.xMin, all.yMin), 1f);
                Put(sheet, new Vector2(all.xMax, all.yMin), 1f);
                Put(sheet, new Vector2(all.xMax, all.yMax), 1f);
                Put(sheet, new Vector2(all.xMin, all.yMax), 1f);
                Quad(sheet, 0, 1, 2, 3);
                return;
            }

            Vector2 middle = _lit.center;
            float widest = new Vector2(Mathf.Max(middle.x, all.width - middle.x), Mathf.Max(middle.y, all.height - middle.y)).magnitude;
            float reach = (widest + Feather) * (1f - _closed * _closed);   // slow at first, ever faster
            float clear = Mathf.Max(0f, reach - Feather), feather = reach - clear;

            const int rings = FadeSteps + 2;
            var mesh = context.Allocate(Around * rings, Around * (rings - 1) * 6);
            for (int ring = 0; ring < rings; ring++)
            {
                float fade = Mathf.Min(1f, ring / (float)FadeSteps);
                float radius = clear + feather * fade + (ring > FadeSteps ? 2f * widest : 0f);
                for (int i = 0; i < Around; i++)
                {
                    float angle = 2f * Mathf.PI * i / Around;
                    Put(mesh, middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, Mathf.SmoothStep(0f, 1f, fade));
                }
            }
            for (int ring = 0; ring < rings - 1; ring++)
                for (int i = 0; i < Around; i++)
                {
                    int next = (i + 1) % Around, inner = ring * Around, outer = inner + Around;
                    Quad(mesh, outer + i, outer + next, inner + next, inner + i);
                }
        }

        void Put(MeshWriteData mesh, Vector2 at, float dark) => mesh.SetNextVertex(new Vertex
        {
            position = new Vector3(at.x, at.y, Vertex.nearZ),
            tint = new Color(0f, 0f, 0f, _alpha * dark),
        });

        static void Quad(MeshWriteData mesh, int a, int b, int c, int d)
        {
            mesh.SetNextIndex((ushort)a);
            mesh.SetNextIndex((ushort)b);
            mesh.SetNextIndex((ushort)c);
            mesh.SetNextIndex((ushort)a);
            mesh.SetNextIndex((ushort)c);
            mesh.SetNextIndex((ushort)d);
        }
    }
}
