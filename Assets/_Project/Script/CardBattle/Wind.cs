using System.Collections.Generic;
using UnityEngine;

// A wind card's gust: for its seconds every enemy troop is carried back along its way, Strength over its mass tiles
// a second, against its own walking. A light one goes backwards, a heavy one only slows. Streaks of air run with it.
public class Wind : MonoBehaviour
{
    const float StreakEvery = 0.03f;
    const float StreakLength = 0.7f;
    const float StreakSpeed = 6f;     // world units a second
    const float StreakLife = 0.35f;
    const float StreakHeight = 0.35f;
    static readonly Color StreakColor = new Color(0.85f, 0.95f, 1f, 0.7f);

    BattleWorld _world;
    WindStats _stats;
    float _left, _streak;

    public static void Blow(BattleWorld world, WindStats stats, Transform parent)
    {
        var go = new GameObject("Wind");
        go.transform.SetParent(parent, false);
        var wind = go.AddComponent<Wind>();
        wind._world = world;
        wind._stats = stats;
        wind._left = stats.seconds;
    }

    void Update()
    {
        if (_world == null || !_world.Playing) return;
        float dt = Time.deltaTime;
        _left -= dt;
        if (_left <= 0f) { Destroy(gameObject); return; }

        float push = _stats.strength * BattleWorld.Tile;
        foreach (var troop in _world.Enemies)
        {
            if (troop == null) continue;
            var stats = troop.Stats;
            float mass = stats != null && stats.mass > 0f ? stats.mass : 1f;
            // No further in a frame than most of its body, so the walls it is pressed against still hold it.
            float most = stats != null ? stats.bodyRadius * 0.9f : 0.1f;
            float step = Mathf.Min(push / mass * dt, most);
            troop.transform.position += _world.Downwind(troop.transform.position) * step;
        }

        _streak -= dt;
        while (_streak <= 0f)
        {
            _streak += StreakEvery;
            Streak();
        }
    }

    // A dash of air by a random enemy, or anywhere between the bases when there are none, running downwind.
    void Streak()
    {
        var enemies = _world.Enemies;
        Vector3 at = enemies.Count > 0 && enemies[Random.Range(0, enemies.Count)] is Troop t && t != null
            ? t.transform.position
            : Vector3.Lerp(_world.PlayerBasePosition, _world.EnemyBasePosition, Random.value);
        at += new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * BattleWorld.Tile * 0.6f;
        at.y = StreakHeight + Random.Range(-0.15f, 0.25f);
        WindStreak.Show(at, _world.Downwind(at), transform);
    }

    sealed class WindStreak : MonoBehaviour
    {
        Vector3 _dir;
        float _age;
        LineRenderer _line;

        public static void Show(Vector3 at, Vector3 dir, Transform parent)
        {
            var go = new GameObject("WindStreak") { layer = BattleVisual.Layer };
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var s = go.AddComponent<WindStreak>();
            s._dir = dir;
            s._line = go.AddComponent<LineRenderer>();
            s._line.sharedMaterial = BattleVisual.LineMaterial;
            s._line.positionCount = 2;
            s._line.startWidth = 0.02f;
            s._line.endWidth = 0.05f;
            s._line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.Draw();
        }

        void Update()
        {
            _age += Time.deltaTime;
            if (_age >= StreakLife) { Destroy(gameObject); return; }
            transform.position += _dir * (StreakSpeed * Time.deltaTime);
            Draw();
        }

        void Draw()
        {
            float k = _age / StreakLife;
            var c = StreakColor;
            c.a *= Mathf.Sin(k * Mathf.PI);
            _line.startColor = _line.endColor = c;
            _line.SetPosition(0, transform.position);
            _line.SetPosition(1, transform.position + _dir * StreakLength);
        }
    }
}
