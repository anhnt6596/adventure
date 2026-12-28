using System.Linq;
using UnityEngine;

// A bar over anything that can be hurt. A troop's is there from first to last; any other's is hidden at full health, and the first hit brings it. The part just lost
// lingers as a pale trail and then drains, so a hit reads even when it was small. On death it empties where its
// owner fell: its health drops to nothing the usual way while the bar fades out. One with a skill has its mana on a thin
// bar right under it. One that stays only for a while has a small round dial over
// the bar, always there, that empties like a clock as its time runs out; its bar is a plain troop's, however big its body.
// What lasts on it shows as a mark at the bar's left end while it lasts: poison, a green drop.
// Nothing standing before it hides it (Look/Overlay).
public class HealthBar : MonoBehaviour
{
    const float FadeTime = 0.2f;
    const int BarSortingOrder = 100;
    const float TrailDrain = 4f;       // fraction of the bar the lost chunk drains per second
    public const float DefaultGap = 0.1f;   // above the top of the visual
    const float Depth = 0.01f;         // layer spacing toward the camera

    static readonly int ColorId = Shader.PropertyToID("_BaseColor");

    Damageable _health;
    const float ManaHeight = 0.6f;     // of the health's
    Transform _back, _trail, _fill, _manaBack, _manaFill;
    System.Func<float> _mana;
    const float PlainWidth = 0.36f;    // a plain troop's bar
    const float BigWidth = 0.62f;      // a boss's or an admiral's
    const float DialSize = 0.07f, DialRim = 0.012f;   // radius
    const int DialSteps = 32;
    Mesh _dial, _rim;
    System.Func<float> _time;
    bool _steady;
    int _always = int.MaxValue;        // the parts from here on show whether it is hurt or not
    Renderer[] _renderers;
    Color[] _colors;
    MaterialPropertyBlock _block;
    float _width, _shown, _trailFrac = 1f, _dead = -1f;
    Camera _view;

    // Sized off the object it rides: as wide as its hit circle, just above its tallest renderer.
    // mana: its share of full, for one that has any; below 0 once it takes no more, and that bar goes. time: the share left of its stay, for one that stays only so long. big: a boss's or an admiral's.
    // steady: shown for as long as it lives, hurt or not.
    public static HealthBar Attach(Damageable health, float gap = DefaultGap, System.Func<float> mana = null,
        System.Func<float> time = null, bool big = false, bool steady = false)
    {
        var owner = health.transform;
        float top = owner.position.y;
        foreach (var r in owner.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);

        var go = new GameObject("HealthBar") { layer = BattleVisual.Layer };
        go.transform.SetParent(owner, false);
        go.transform.position = new Vector3(owner.position.x, top + gap, owner.position.z);

        var bar = go.AddComponent<HealthBar>();
        bar._health = health;
        bar._steady = steady;
        bar._shown = steady ? 1f : 0f;
        bar._width = big ? BigWidth : time != null ? PlainWidth : Mathf.Clamp(health.HitRadius * 1.8f, 0.3f, 1.2f);   // a big body still gets a short bar
        float height = Mathf.Clamp(bar._width * 0.1f, 0.035f, 0.08f);
        var fill = health.Team == Teams.Player ? BattleColors.HealthPlayer : BattleColors.HealthEnemy;

        bar._back = bar.Quad(new Vector3(bar._width + height * 0.4f, height * 1.4f, 1f), 0f);
        bar._trail = bar.Quad(new Vector3(bar._width, height, 1f), -Depth);
        bar._fill = bar.Quad(new Vector3(bar._width, height, 1f), -2f * Depth);
        var parts = new System.Collections.Generic.List<Transform> { bar._back, bar._trail, bar._fill };
        var colors = new System.Collections.Generic.List<Color> { BattleColors.HealthBack, BattleColors.HealthTrail, fill };
        if (mana != null)
        {
            bar._mana = mana;
            float thin = height * ManaHeight, below = -(height * 1.4f + thin) * 0.5f;
            var back = bar._manaBack = bar.Quad(new Vector3(bar._width + height * 0.4f, thin + height * 0.4f, 1f), 0f);
            bar._manaFill = bar.Quad(new Vector3(bar._width, thin, 1f), -Depth);
            back.localPosition += Vector3.up * below;
            bar._manaFill.localPosition += Vector3.up * below;
            parts.Add(back);
            parts.Add(bar._manaFill);
            colors.Add(BattleColors.HealthBack);
            colors.Add(BattleColors.Mana);
        }
        if (time != null)
        {
            bar._time = time;
            bar._always = parts.Count;
            var middle = Vector3.up * (height * 1.4f + DialSize + DialRim);
            var (back, whole) = bar.Round(middle);
            Sweep(whole, DialSize + DialRim, 1f);
            var (left, dial) = bar.Round(middle + Vector3.back * Depth);
            Sweep(bar._dial = dial, DialSize, 1f);
            bar._rim = whole;
            parts.Add(back);
            parts.Add(left);
            colors.Add(BattleColors.TimeBack);
            colors.Add(BattleColors.TimeLeft);
        }
        {
            float r = height * 1.3f;
            var at = new Vector3(-(bar._width + height * 0.4f) * 0.5f - r * 1.2f, 0f, 0f);
            var (rim, rimMesh) = bar.Round(at);
            Drop(rimMesh, r * 1.25f);
            var (drop, dropMesh) = bar.Round(at + Vector3.back * Depth);
            Drop(dropMesh, r);
            bar._rim2 = rimMesh;
            bar._drop = dropMesh;
            bar._poisonAt = parts.Count;
            parts.Add(rim);
            parts.Add(drop);
            colors.Add(BattleColors.MarkRim);
            colors.Add(BattleColors.Poisoned);
        }
        bar._renderers = parts.ConvertAll(p => p.GetComponent<Renderer>()).ToArray();
        // Transparent quads are otherwise sorted by distance, and the scaled trail's centre can come out nearer
        // than the fill's, drawing the trail over the whole bar. Fixed order: back, trail, fill.
        for (int i = 0; i < bar._renderers.Length; i++) bar._renderers[i].sortingOrder = BarSortingOrder + i;
        bar._colors = colors.ToArray();
        bar._block = new MaterialPropertyBlock();
        bar.Apply();
        // Let go of the owner the moment the health runs out: the owner is destroyed at once on death. Before Died,
        // since a child still attached when the owner's destroy is called never updates again, even once let go.
        health.HealthChanged += () => { if (bar != null && !health.IsAlive) bar.Orphan(); };
        health.Died += _ => { if (bar != null) bar.Orphan(); };
        return bar;
    }

    // Poison lasting on its owner (Poison).
    public bool Poisoned { get; set; }
    int _poisonAt = int.MaxValue;
    Mesh _drop, _rim2;

    // A drop facing the camera, its point up: round below, radius r.
    static void Drop(Mesh mesh, float r)
    {
        var points = new System.Collections.Generic.List<Vector3> { Vector3.zero, new Vector3(0f, r * 1.45f, 0f) };
        for (int i = 0; i <= DialSteps; i++)
        {
            float a = Mathf.Lerp(35f, 325f, i / (float)DialSteps) * Mathf.Deg2Rad;
            points.Add(new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * r);
        }
        points.Add(points[1]);
        mesh.SetVertices(points);
        mesh.SetTriangles(Enumerable.Range(0, points.Count - 2).SelectMany(i => new[] { 0, i + 1, i + 2 }).ToArray(), 0);
        mesh.RecalculateBounds();
    }

    Transform Quad(Vector3 scale, float z)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());
        q.layer = BattleVisual.Layer;
        q.transform.SetParent(transform, false);
        q.transform.localPosition = new Vector3(0f, 0f, z);
        q.transform.localScale = scale;
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = AssetService.Get<Material>("Look/Overlay");
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return q.transform;
    }

    // A disc facing the camera, its mesh for Sweep to fill.
    (Transform, Mesh) Round(Vector3 at)
    {
        var go = new GameObject("Dial") { layer = BattleVisual.Layer };
        go.transform.SetParent(transform, false);
        go.transform.localPosition = at;
        var mesh = go.AddComponent<MeshFilter>().sharedMesh = new Mesh { name = "Dial" };
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = AssetService.Get<Material>("Look/Overlay");
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return (go.transform, mesh);
    }

    // What is left of the disc, by share: its edge goes round clockwise from the top, eating it away.
    static void Sweep(Mesh mesh, float radius, float share)
    {
        for (int i = 0; i <= DialSteps; i++)
        {
            float a = Mathf.Lerp(1f - Mathf.Clamp01(share), 1f, i / (float)DialSteps) * 2f * Mathf.PI;
            Rim[i + 1] = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f) * radius;
        }
        mesh.SetVertices(Rim);
        if (mesh.GetIndexCount(0) == 0) mesh.SetTriangles(Fan, 0);
        mesh.RecalculateBounds();
    }

    static readonly Vector3[] Rim = new Vector3[DialSteps + 2];   // the middle first
    static readonly int[] Fan = Enumerable.Range(0, DialSteps).SelectMany(i => new[] { 0, i + 1, i + 2 }).ToArray();

    void OnDestroy()
    {
        if (_dial != null) Destroy(_dial);
        if (_rim != null) Destroy(_rim);
        if (_drop != null) Destroy(_drop);
        if (_rim2 != null) Destroy(_rim2);
    }

    // Its owner is gone: the bar lets go of it, so it outlives the body, and plays out the death on its own.
    void Orphan()
    {
        if (_dead >= 0f) return;
        _dead = 0f;
        if (_time == null || _time() > 0f) _shown = 1f;   // its time up, it just goes
        transform.SetParent(null, true);
    }

    void LateUpdate()
    {
        float frac;
        if (_dead >= 0f)
        {
            _dead += Time.deltaTime;
            frac = 0f;
            _shown = Mathf.MoveTowards(_shown, 0f, Time.deltaTime / FadeTime);
            if (_shown <= 0f) { Destroy(gameObject); return; }
        }
        else
        {
            if (_health == null) return;
            float max = _health.MaxHp;
            frac = max > 0f ? Mathf.Clamp01(_health.Hp / max) : 0f;
            bool hurt = (_steady || frac < 0.999f) && _health.IsAlive;
            // Shows at once on the first hit; only the fade-out at full health is gradual.
            _shown = hurt ? 1f : Mathf.MoveTowards(_shown, 0f, Time.deltaTime / FadeTime);
        }

        if (frac > _trailFrac) _trailFrac = frac;
        else _trailFrac = Mathf.MoveTowards(_trailFrac, frac, TrailDrain * Time.deltaTime);

        Span(_fill, frac);
        Span(_trail, _trailFrac);
        if (_mana != null)
        {
            float full = _dead >= 0f ? 0f : _mana();
            if (full < 0f)
            {
                _mana = null;
                _manaBack.gameObject.SetActive(false);
                _manaFill.gameObject.SetActive(false);
            }
            else Span(_manaFill, full);
        }
        if (_time != null && _dead < 0f) Sweep(_dial, DialSize, _time());

        if (_view == null) _view = Camera.main;
        if (_view != null) transform.rotation = _view.transform.rotation;
        Apply();
    }

    // Left-anchored: the bar empties toward its left end.
    void Span(Transform part, float frac)
    {
        var s = part.localScale;
        s.x = Mathf.Max(0.0001f, _width * frac);
        part.localScale = s;
        var p = part.localPosition;
        p.x = (frac - 1f) * _width * 0.5f;
        part.localPosition = p;
    }

    void Apply()
    {
        for (int i = 0; i < _renderers.Length; i++)
        {
            float shown = i >= _always && _dead < 0f ? 1f : _shown;
            if (i >= _poisonAt && i < _poisonAt + 2 && (!Poisoned || _dead >= 0f)) shown = 0f;
            _renderers[i].enabled = shown > 0f;
            var c = _colors[i];
            c.a *= shown;
            _block.SetColor(ColorId, c);
            _renderers[i].SetPropertyBlock(_block);
        }
    }
}
