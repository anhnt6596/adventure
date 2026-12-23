using UnityEngine;

// A bar over anything that can be hurt. Hidden at full health; the first hit fades it in. The part just lost
// lingers as a pale trail and then drains, so a hit reads even when it was small. On death it empties where its
// owner fell: its health drops to nothing the usual way while the bar fades out. One with a skill has its mana on a thin
// bar right under it, and shows both as soon as there is any.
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
    Transform _back, _trail, _fill, _manaFill;
    System.Func<float> _mana;
    Renderer[] _renderers;
    Color[] _colors;
    MaterialPropertyBlock _block;
    float _width, _shown, _trailFrac = 1f, _dead = -1f;
    Camera _view;

    // Sized off the object it rides: as wide as its hit circle, just above its tallest renderer.
    // mana: its share of full, for one that has any.
    public static void Attach(Damageable health, float gap = DefaultGap, System.Func<float> mana = null)
    {
        var owner = health.transform;
        float top = owner.position.y;
        foreach (var r in owner.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);

        var go = new GameObject("HealthBar") { layer = BattleVisual.Layer };
        go.transform.SetParent(owner, false);
        go.transform.position = new Vector3(owner.position.x, top + gap, owner.position.z);

        var bar = go.AddComponent<HealthBar>();
        bar._health = health;
        bar._width = Mathf.Clamp(health.HitRadius * 1.8f, 0.3f, 1.2f);   // a big body still gets a short bar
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
            var back = bar.Quad(new Vector3(bar._width + height * 0.4f, thin + height * 0.4f, 1f), 0f);
            bar._manaFill = bar.Quad(new Vector3(bar._width, thin, 1f), -Depth);
            back.localPosition += Vector3.up * below;
            bar._manaFill.localPosition += Vector3.up * below;
            parts.Add(back);
            parts.Add(bar._manaFill);
            colors.Add(BattleColors.HealthBack);
            colors.Add(BattleColors.Mana);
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
        r.sharedMaterial = BattleVisual.Blended;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return q.transform;
    }

    // Its owner is gone: the bar lets go of it, so it outlives the body, and plays out the death on its own.
    void Orphan()
    {
        if (_dead >= 0f) return;
        _dead = 0f;
        _shown = 1f;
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
            bool hurt = (frac < 0.999f || _mana != null && _mana() > 0f) && _health.IsAlive;
            // Shows at once on the first hit; only the fade-out at full health is gradual.
            _shown = hurt ? 1f : Mathf.MoveTowards(_shown, 0f, Time.deltaTime / FadeTime);
        }

        if (frac > _trailFrac) _trailFrac = frac;
        else _trailFrac = Mathf.MoveTowards(_trailFrac, frac, TrailDrain * Time.deltaTime);

        Span(_fill, frac);
        Span(_trail, _trailFrac);
        if (_mana != null) Span(_manaFill, _dead >= 0f ? 0f : _mana());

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
            _renderers[i].enabled = _shown > 0f;
            var c = _colors[i];
            c.a *= _shown;
            _block.SetColor(ColorId, c);
            _renderers[i].SetPropertyBlock(_block);
        }
    }
}
