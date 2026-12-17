using System.Collections.Generic;
using UnityEngine;

// An artillery card's shell: it drops straight out of the sky onto the spot it was called on, a ring on the ground
// showing where it will fall, and bursts there, hurting every hostile in the blast, flyers too. Its colors may add
// shrapnel that bounces off to burst again nearby, and a cloud of smoke left on the spot that keeps on hurting.
public class Artillery : MonoBehaviour
{
    const float DropHeight = 9f;
    const float ShellSize = 0.35f;
    const float SmokeTick = 0.5f;          // seconds between the smoke's bites
    const float SmokePuffEvery = 0.15f;
    static readonly Color Warning = new Color(1f, 0.3f, 0.2f);
    static readonly Color ShellColor = new Color(0.15f, 0.15f, 0.17f);
    static readonly Color ShrapnelColor = new Color(1f, 0.6f, 0.2f);
    static readonly Color SmokeColor = new Color(0.4f, 0.4f, 0.43f);
    static readonly List<IDamageable> Buffer = new List<IDamageable>();

    ArtilleryStats _stats;
    float _scale;     // the card's level and gear on its damage
    int _shrapnel;
    float _smoke;     // seconds of smoke left on the spot after the burst; 0 for none
    int _team;
    Vector3 _at;
    Transform _shell;
    LineRenderer _ring;
    float _t, _tick, _puff;
    bool _landed;

    public static void Fire(Vector3 at, ArtilleryStats stats, float scale, int shrapnel, float smoke, int team, Transform parent)
    {
        at.y = 0f;
        var go = new GameObject("Artillery") { layer = BattleVisual.Layer };
        go.transform.SetParent(parent, false);
        go.transform.position = at;
        var a = go.AddComponent<Artillery>();
        a._stats = stats;
        a._scale = scale;
        a._shrapnel = shrapnel;
        a._smoke = smoke;
        a._team = team;
        a._at = at;
        a._ring = BattleVisual.Ring(go.transform, stats.radius * BattleWorld.Tile, Warning);
        a._ring.transform.localPosition = Vector3.up * 0.04f;
        a._shell = BattleVisual.Model(go.transform, PrimitiveType.Sphere, Vector3.one * ShellSize, ShellColor).transform;
        a._shell.position = at + Vector3.up * DropHeight;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (!_landed)
        {
            _t += dt / Mathf.Max(0.05f, _stats.fallTime);
            // Falling faster as it comes, the ring pulsing quicker.
            _shell.position = _at + Vector3.up * (DropHeight * (1f - _t * _t));
            float pulse = 0.6f + 0.4f * Mathf.Sin(_t * _t * 40f);
            _ring.startColor = _ring.endColor = new Color(Warning.r, Warning.g, Warning.b, pulse);
            if (_t < 1f) return;
            Land();
            return;
        }

        if (_smoke <= 0f) { Destroy(gameObject); return; }
        _smoke -= dt;
        _tick -= dt;
        if (_tick <= 0f)
        {
            _tick = SmokeTick;
            Hurt(_at, _stats.smokeDps * SmokeTick * _scale, _stats.radius * BattleWorld.Tile);
        }
        _puff -= dt;
        if (_puff <= 0f)
        {
            _puff = SmokePuffEvery;
            var dir = Random.insideUnitSphere * 0.3f;
            dir.y = Mathf.Abs(dir.y) + 0.3f;
            Spray.Create(1.2f, -0.6f).Add(_at + Random.insideUnitSphere * _stats.radius * BattleWorld.Tile * 0.7f,
                dir, Random.Range(0.18f, 0.3f), SmokeColor);
        }
    }

    void Land()
    {
        _landed = true;
        Destroy(_shell.gameObject);
        Destroy(_ring.gameObject);
        float radius = _stats.radius * BattleWorld.Tile;
        DeathBlast.Go(_at, _stats.damage * _scale, DamageKind.Physical, true, radius, _team);
        for (int i = 0; i < _shrapnel; i++)
        {
            var off = Random.insideUnitCircle.normalized * Random.Range(0.8f, 1.6f) * radius;
            BattleShell.Launch(_at + Vector3.up * 0.3f, _at + new Vector3(off.x, 0f, off.y), _stats.shrapnelFlight,
                _stats.shrapnelDamage * _scale, _stats.shrapnelRadius * BattleWorld.Tile, _team, ShrapnelColor, null,
                hitsAir: true);
        }
    }

    void Hurt(Vector3 at, float damage, float radius)
    {
        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.Overlap(at, radius, _team, Buffer);
        foreach (var d in Buffer)
            if (d != null && d.Team != Teams.Universal) Harm.Deal(d, damage, DamageKind.Physical, null);
    }
}
