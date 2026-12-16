using System.Collections.Generic;
using UnityEngine;

// A spiked roller: a wide drum set rolling in a straight line, hopping a little as it goes. Every hostile inside the
// strip it sweeps takes its damage once. At the end of its run it gives one last bounce and drops into the ground.
public class SpikeWheel : MonoBehaviour, IDealsDamage
{
    const float Diameter = 0.5f, SpikeSize = 0.1f;
    const int SpikesRound = 8;
    const float SpikeRowEvery = 0.45f;                 // spike rings along the drum
    const float HopHeight = 0.12f, HopEvery = 0.6f;    // a small bounce, once per this much rolled
    const float EndTime = 0.7f;                         // the last bounce and the drop, all told
    const float EndHop = 0.4f;                          // how high the last bounce goes
    static readonly Color Body = new Color(0.45f, 0.32f, 0.2f);
    static readonly Color Spike = new Color(0.75f, 0.75f, 0.78f);
    static readonly List<IDamageable> Buffer = new List<IDamageable>();

    RollerStats _stats;
    public DamageKind DamageKind => _stats != null ? _stats.damageKind : DamageKind.Physical;
    Vector3 _dir;
    float _rolled, _length, _speed, _halfWidth, _sink = -1f;
    int _team;
    Transform _axle, _drum;
    readonly HashSet<IDamageable> _hit = new HashSet<IDamageable>();

    public static void Launch(Vector3 at, Vector3 dir, float length, RollerStats stats, int team, Transform parent)
    {
        var go = new GameObject("SpikeWheel") { layer = BattleVisual.Layer };
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(at.x, 0f, at.z);
        go.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
        var w = go.AddComponent<SpikeWheel>();
        w._stats = stats;
        w._dir = dir;
        w._team = team;
        w._length = length;
        w._speed = stats.speed * BattleWorld.Tile;
        w._halfWidth = stats.width * BattleWorld.Tile * 0.5f;

        // The drum lies across the path (its axis is local X) and turns about it.
        w._axle = new GameObject("Axle").transform;
        w._axle.SetParent(go.transform, false);
        w._axle.localPosition = new Vector3(0f, Diameter * 0.5f, 0f);
        w._drum = new GameObject("Drum").transform;
        w._drum.SetParent(w._axle, false);
        float width = w._halfWidth * 2f;
        var body = BattleVisual.Model(w._drum, PrimitiveType.Cylinder, new Vector3(Diameter, width * 0.5f, Diameter), Body);
        body.transform.localPosition = Vector3.zero;
        body.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        for (float x = -width * 0.5f + SpikeRowEvery * 0.5f; x < width * 0.5f; x += SpikeRowEvery)
            for (int i = 0; i < SpikesRound; i++)
            {
                float a = Mathf.PI * 2f * (i + (Mathf.RoundToInt(x / SpikeRowEvery) % 2) * 0.5f) / SpikesRound;
                var spike = BattleVisual.Model(w._drum, PrimitiveType.Cube, Vector3.one * SpikeSize, Spike);
                spike.transform.localPosition = new Vector3(x, Mathf.Sin(a) * (Diameter * 0.5f + SpikeSize * 0.3f),
                                                            Mathf.Cos(a) * (Diameter * 0.5f + SpikeSize * 0.3f));
                spike.transform.localRotation = Quaternion.Euler(a * Mathf.Rad2Deg, 0f, 0f);
            }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (_sink >= 0f)
        {
            // First half: one last bounce, still rolling on. Second half: down through the ground, faster and faster.
            _sink += dt / EndTime;
            float y = Diameter * 0.5f;
            if (_sink < 0.5f)
            {
                float k = _sink / 0.5f;
                y += 4f * EndHop * k * (1f - k);
                float on = _speed * 0.5f * dt;
                transform.position += _dir * on;
                _drum.Rotate(Vector3.right, on / (Diameter * 0.5f) * Mathf.Rad2Deg, Space.Self);
            }
            else
            {
                float k = (_sink - 0.5f) / 0.5f;
                y -= k * k * Diameter * 2f;
            }
            _axle.localPosition = new Vector3(0f, y, 0f);
            if (_sink >= 1f) Destroy(gameObject);
            return;
        }

        float step = Mathf.Min(_speed * dt, _length - _rolled);
        _rolled += step;
        transform.position += _dir * step;
        _drum.Rotate(Vector3.right, step / (Diameter * 0.5f) * Mathf.Rad2Deg, Space.Self);
        float hop = Mathf.Abs(Mathf.Sin(_rolled / HopEvery * Mathf.PI)) * HopHeight;
        _axle.localPosition = new Vector3(0f, Diameter * 0.5f + hop, 0f);

        CombatWorld.Instance.Rebuild();
        CombatWorld.Instance.OverlapBox(transform.position, _dir, _halfWidth, Diameter * 0.5f, _team, Buffer);
        foreach (var d in Buffer)
        {
            if (d == null || d.Team == Teams.Universal || Troop.IsFlying(d) || !_hit.Add(d)) continue;
            Harm.Deal(d, _stats.damage, this);
        }

        if (_rolled >= _length) _sink = 0f;
    }
}
