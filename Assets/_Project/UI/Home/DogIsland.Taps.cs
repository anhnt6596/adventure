using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

// Tapping a building, as in island-features.js: it squashes and glows under the finger, and its feature opens at
// once. A drag that starts on a building only turns the island.
public sealed partial class DogIsland
{
    // In the order dog_island_dump.js writes them (spot).
    public enum Building { Castle, Wheel, Chests, Ship, Balloon, Lighthouse, Fishing, Market, Lookout }

    const float TagTail = 17f;    // how far a label's point (.bubble__tail) reaches below it
    const float DragSlop = 14f;   // panel units a finger may slip and still tap
    static readonly int Flash = Shader.PropertyToID("_Flash");

    sealed class Spot
    {
        public Transform node;
        public Vector3 size;      // of the tap box, looser than the building, standing on its foot
        public Renderer[] renderers;
        public float height = 1f, speed, glow, shown;
        public bool shut;         // not there yet: no answer to a finger, as if it were ground
        public VisualElement tag;
        public float? point;      // how far above its foot the label points; none: over its top
    }

    public event Action<Building> Tapped;
    readonly List<Spot> _spots = new();
    // The still land and houses, which hide a building behind them from a tap.
    readonly List<(Transform node, Mesh mesh)> _solid = new();
    List<(Transform node, Vector3[] points, int[] indices)> _walls;   // their shapes, taken out at the first tap
    MaterialPropertyBlock _flash;
    Spot _press;
    Vector2 _pressAt;

    void ReadSpots(BinaryReader r, List<Transform> all)
    {
        _flash = new MaterialPropertyBlock();
        foreach (var _ in Enum.GetValues(typeof(Building)))
        {
            var node = all[r.ReadUInt16()];
            _spots.Add(new Spot { node = node, size = Vec(r), renderers = node.GetComponentsInChildren<Renderer>(true) });
        }
    }

    // Keeps a lobby label at a building while the island turns: over its top, or its tail's tip at a point this far
    // above the building's foot.
    public void Hang(Building building, VisualElement tag, float? point = null)
    {
        var spot = _spots[(int)building];
        spot.tag = tag;
        spot.point = point;
    }

    Spot SpotAt(Vector2 at)
    {
        var size = _page.layout.size;
        var ray = _eye.ViewportPointToRay(new Vector3(at.x / size.x, 1f - at.y / size.y));
        Spot best = null;
        float near = float.PositiveInfinity;
        foreach (var spot in _spots)
        {
            if (spot.shut || !spot.node.gameObject.activeInHierarchy) continue;
            var box = new Bounds(spot.node.position + Vector3.up * (spot.size.y * .5f), spot.size);
            if (!box.IntersectRay(ray, out float distance) || distance >= near) continue;
            best = spot;
            near = distance;
        }
        return best != null && !Hidden(ray, near) ? best : null;
    }

    bool Hidden(Ray ray, float far)
    {
        _walls ??= _solid.ConvertAll(s => (s.node, s.mesh.vertices, s.mesh.triangles));
        foreach (var (node, points, indices) in _walls)
        {
            var from = node.InverseTransformPoint(ray.origin);
            var along = node.InverseTransformVector(ray.direction);
            for (int i = 0; i < indices.Length; i += 3)
            {
                var a = points[indices[i]];
                var u = points[indices[i + 1]] - a;
                var v = points[indices[i + 2]] - a;
                var p = Vector3.Cross(along, v);
                float det = Vector3.Dot(u, p);
                if (Mathf.Abs(det) < 1e-7f) continue;
                var s = from - a;
                float x = Vector3.Dot(s, p) / det;
                if (x < 0f || x > 1f) continue;
                var q = Vector3.Cross(s, u);
                float y = Vector3.Dot(along, q) / det;
                if (y < 0f || x + y > 1f) continue;
                float t = Vector3.Dot(v, q) / det;
                if (t > 0f && t < far) return true;
            }
        }
        return false;
    }

    void Tap(Spot spot, Vector2 at)
    {
        Bounce(spot);
        _page.Add(new TapBurst(at));
        Tapped?.Invoke((Building)_spots.IndexOf(spot));
    }

    static void Bounce(Spot spot)
    {
        spot.speed = 3.4f;
        spot.glow = 1f;
    }

    void MoveSpots(float dt)
    {
        foreach (var spot in _spots)
        {
            bool held = spot == _press;
            // A light spring: squash while held, overshoot on release.
            spot.speed += ((held ? .9f : 1f) - spot.height) * 260f * dt;
            spot.speed *= Mathf.Exp(-9f * dt);
            spot.height += spot.speed * dt;
            float wide = 1f + (1f - spot.height) * .45f;
            spot.node.localScale = new Vector3(wide, spot.height, wide);

            spot.glow = Mathf.Max(0f, spot.glow - dt * 2.2f);
            float light = Mathf.Max(spot.glow * .3f, held ? .2f : 0f);
            if (light == spot.shown) continue;
            spot.shown = light;
            _flash.SetFloat(Flash, light);
            foreach (var part in spot.renderers) part.SetPropertyBlock(light > 0f ? _flash : null);
        }
    }

    // After the camera has moved. A label whose building is out of view waits at the edge of the page.
    void PlaceTags()
    {
        var page = _page.layout.size;
        foreach (var spot in _spots)
        {
            if (spot.tag == null) continue;
            ShowTag(spot);
            var size = spot.tag.layout.size;
            if (!float.IsFinite(size.x) || !float.IsFinite(size.y)) continue;
            var at = _eye.WorldToViewportPoint(spot.node.position + Vector3.up * (spot.point ?? spot.size.y + .4f));
            float half = size.x * .5f + 20f, x = at.x * page.x, y = (1f - at.y) * page.y - (spot.point.HasValue ? TagTail : 0f);
            float top = size.y + 20f;
            spot.tag.style.left = Mathf.Clamp(x, half, Mathf.Max(half, page.x - half));
            spot.tag.style.top = Mathf.Clamp(y, top, Mathf.Max(top, page.y - 12f));
        }
    }

    // A ring and seven sparks where the finger was.
    sealed class TapBurst : VisualElement
    {
        const float Seconds = .5f;
        readonly float _start = Time.unscaledTime;

        public TapBurst(Vector2 at)
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = at.x;
            style.top = at.y;
            generateVisualContent += Draw;
            schedule.Execute(() =>
            {
                if (Time.unscaledTime - _start >= Seconds) RemoveFromHierarchy();
                else MarkDirtyRepaint();
            }).Every(Kit.EachFrame);
        }

        void Draw(MeshGenerationContext context)
        {
            float t = Mathf.Clamp01((Time.unscaledTime - _start) / Seconds), ease = 1f - (1f - t) * (1f - t);
            var pen = context.painter2D;
            pen.lineWidth = 9f;
            pen.strokeColor = new Color(1f, .953f, .722f, 1f - ease);
            pen.BeginPath();
            pen.Arc(Vector2.zero, Mathf.Lerp(14f, 88f, ease), 0f, 360f);
            pen.Stroke();
            pen.fillColor = new Color(1f, .847f, .31f, 1f - ease);
            for (int i = 0; i < 7; i++)
            {
                float turn = i * Mathf.PI * 2f / 7f;
                pen.BeginPath();
                pen.Arc(new Vector2(Mathf.Sin(turn), -Mathf.Cos(turn)) * Mathf.Lerp(22f, 118f, ease),
                    Mathf.Lerp(8f, 2f, ease), 0f, 360f);
                pen.Fill();
            }
        }
    }
}
